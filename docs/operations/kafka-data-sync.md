# Đồng bộ dữ liệu trên production

## Cấu hình triển khai ngày 30/10/2026

- Bastion/Proxmox: `100.69.92.109`.
- Kubernetes master/worker: `10.10.10.60` / `10.10.10.61`.
- LXC 101 (`10.10.10.51`, database `postgres`): sở hữu Identity, Profile, Governance.
- LXC 103 (`10.10.10.53`, database `postgres`): sở hữu Taxonomy, Content, Interaction, Communication.
- Kafka: namespace `backend`, bootstrap `kafka.backend.svc.cluster.local:9092`.
- Kafka KRaft một broker; dữ liệu lưu tại `/var/lib/fhub-kafka` trên worker.

Không lưu mật khẩu SSH/DB trong mã nguồn. Worker lấy cấu hình từ
`fhub-common-config` và Secret `fhub-backend-secrets`.

## Hai cơ chế phục vụ hai nhu cầu

### Liên kết các bảng thuộc DB khác

Mã nguồn hiện dùng SQL liên schema, ví dụ Governance đọc/kiểm duyệt Content và
Taxonomy cập nhật Profile.MutedTags. PostgreSQL không tự tìm các schema này trên
LXC khác. `postgres_fdw` liên kết 58 bảng, giữ mỗi bảng tại DB sở hữu:

- LXC 101 liên kết 38 bảng Taxonomy, Content, Interaction, Communication.
- LXC 103 liên kết 20 bảng Identity, Profile, Governance.
- Chỉ ánh xạ cho DB login đang dùng; không tạo user mapping cho PUBLIC.
- Không sao chép bảng, không ghi đè bảng thật nếu phát hiện xung đột sở hữu.
- Init container tạo bảng liên kết còn thiếu, cập nhật cột thêm mới/đổi kiểu và
  cập nhật user mapping khi credential đổi. Xóa cột cần migration tường minh.

Đọc/ghi qua liên kết tác động bảng gốc, nên các truy vấn hiện có thấy dữ liệu
hiện tại của DB sở hữu. DB từ xa phải truy cập được. Transaction có nhiều DB
không có bảo đảm atomic commit hai pha; tránh thiết kế nghiệp vụ mới phụ thuộc
vào đặc tính này. Xem [tài liệu PostgreSQL 15](https://www.postgresql.org/docs/15/postgres-fdw.html).

### Đồng bộ vòng đời tài khoản qua Kafka

Các bảng sau là những thực thể khác nhau, cần tạo/cập nhật theo Identity:

| Nguồn | Bảng nhận |
| --- | --- |
| Identity.Users | Profile.UserProfiles, Interaction.EngagementAccounts, Communication.CommunicationAccounts |
| Identity.Staff | Governance.GovernanceAccounts, Communication.CommunicationAccounts |

Trigger AFTER INSERT/UPDATE/DELETE ghi `Sync.Outbox` trong cùng transaction với
Identity. Thay đổi login/session/password không tạo sự kiện; thay đổi trạng thái
và xóa tài khoản có tạo sự kiện. Topic `identity.account-changed.v1` có 3 partition,
key là `user:<id>` hoặc `staff:<id>` để phân biệt hai loại ID.

Worker `data-sync` chỉ đánh dấu PublishedAt sau ACK của Kafka. Consumer chỉ commit
offset sau khi transaction trên cả hai DB hoàn tất. `Sync.ProjectionVersions`
trên mỗi DB bỏ qua sự kiện trùng/cũ; lỗi giữa hai lần commit sẽ được thử lại.
Đây là at-least-once với ghi đích idempotent, không phải distributed transaction.
Xem [hướng dẫn consumer/producer](https://docs.confluent.io/kafka-clients/python/current/overview.html).

Sự kiện chỉ có loại/ID tài khoản, trạng thái hoạt động và thời điểm xóa. Không có
password hash, token, email hay nội dung hồ sơ. Upsert giữ nguyên tên hồ sơ đã có,
điểm uy tín, ID và tùy chọn thông báo. Hồ sơ thiếu tên được tạo với `User <id>`;
luồng đăng ký hiện tại vẫn ghi tên thật do người dùng cung cấp.

Snapshot ban đầu chỉ chạy một lần; đối soát tài khoản nguồn hiện có chạy mỗi giờ.
Soft-delete và hard-delete đều được capture. Outbox được giữ để phục vụ điều tra
và replay. Không tự xóa hàng nghiệp vụ không khớp: cần xác định chủ sở hữu trước.

## CI/CD

- `data-sync-tests.yml` chạy integration test PostgreSQL 15, được gọi từ CI và CD.
- CD chỉ build sau khi test sync đạt; build thêm image `fhub-data-sync`.
- Image dịch vụ được pin theo `sha-<7 ký tự commit>`.
- Chuẩn hóa khoảng trắng thừa trong cấu hình DB trước khi tạo Secret. Cụm thực tế
  có khoảng trắng thừa ở DB_HIGH_THROUGHPUT_PASSWORD và DB_IAM_MASTER_HOST;
  đã sửa hai giá trị này mà không đổi mật khẩu DB.
- Triển khai Kafka và đợi tạo topic trước; đợi các dịch vụ sở hữu schema rollout
  xong rồi mới triển khai/khởi động lại data-sync để refresh liên kết.
- Rollout thất bại làm job thất bại. Các lần triển khai production được tuần tự hóa.

Lần cài đặt trực tiếp dùng image `docker.io/library/fhub-data-sync:repair-20261030-v2`,
đã import vào containerd trên cả hai node. Bản tar được giữ tại Bastion:
`/root/fhub-sync-repair/data-sync-v2.tar`. CD sau khi push thay đổi sẽ dùng image
Docker Hub theo SHA và không cần bản tar này.

## Kiểm tra vận hành

Chạy từ master:

```sh
kubectl get pods -n backend
kubectl logs deployment/data-sync -n backend -c migrate --tail=30
kubectl logs deployment/data-sync -n backend -c data-sync --tail=60
kubectl exec deployment/data-sync -n backend -c data-sync -- python worker.py health
kubectl exec kafka-0 -n backend -- /opt/kafka/bin/kafka-consumer-groups.sh \
  --bootstrap-server localhost:9092 --describe --group fhub-account-projections-v1
```

Kiểm tra backlog trên DB nguồn:

```sql
SELECT count(*) FROM "Sync"."Outbox" WHERE "PublishedAt" IS NULL;
SELECT "ActorType", "ActorId", "EventId", "AppliedAt"
FROM "Sync"."ProjectionVersions" ORDER BY "AppliedAt" DESC;
```

Đối soát lại các tài khoản đang có trong Identity mà không sửa dữ liệu nguồn:

```sh
kubectl exec deployment/data-sync -n backend -c data-sync -- python worker.py reconcile
```

Kafka retention là 7 ngày, tối đa khoảng 256 MiB mỗi partition, segment 64 MiB.
Nếu consumer dừng lâu hơn retention hoặc mất ổ Kafka, cần replay outbox được giữ
lại, đặc biệt với tài khoản đã hard-delete (không còn trong snapshot nguồn).
Chỉ sau khi xác định khoảng sự kiện cần phục hồi, đặt PublishedAt=NULL cho các
EventId tương ứng. Version guard giúp replay không ghi đè trạng thái mới hơn.

Theo dõi backlog, consumer lag, log retry, dung lượng outbox và ổ worker.
Kafka một broker và hostPath **chưa có HA**. Worker/node hoặc DB ngừng hoạt động
sẽ ảnh hưởng chức năng phụ thuộc; mở rộng HA cần thêm broker/node và storage phù hợp.

## Bằng chứng kiểm tra trực tiếp

- 10 integration test đạt: atomic outbox, retry/ACK, duplicate/stale event,
  rollback đích, phân biệt user/staff trùng ID, giữ dữ liệu riêng, reconciliation,
  FDW đọc/ghi/rollback và bảo vệ bảng thật.
- Tạo user thử ID 9 và staff thử ID 7 bằng email `example.invalid`, không có password.
  Tạo mới → SUSPENDED → ACTIVE → DELETED → hard-delete đều đến đủ hai DB;
  các hàng thử đã được dọn, giữ version tombstone chống replay.
- Dừng Kafka, xếp 14 sự kiện vào outbox, bật lại Kafka: backlog về 0,
  version trên cả hai DB khớp; lag cả 3 partition bằng 0. Topic/offset tồn tại
  sau khi pod Kafka được tạo lại.
- Số bản ghi qua cả 58 liên kết khớp DB sở hữu.
- Không có profile/governance/engagement/communication account mồ côi;
  CampusId/MajorId trên profile không tham chiếu ID thiếu.
- Sau dọn dữ liệu thử: Users=8, Staff=6, UserProfiles=8,
  GovernanceAccounts=6, EngagementAccounts=8, CommunicationAccounts=14.
- Cả 7 endpoint `/health` trả HTTP 200. Probe worker có timeout 5 giây
  để đủ thời gian khởi động Python dưới CPU limit; bản cấu hình cuối không restart.

## Backup và rollback

Backup trước thay đổi nằm trên Bastion, thư mục chỉ root truy cập:
`/root/fhub-backups/kafka-sync-20261030/`:

- `lxc-101.dump`, `lxc-103.dump`: pg_dump custom format.
- `backend-before.yaml`: cấu hình Kubernetes trước thay đổi, có chứa Secret.

Không tải các file này vào Git. Trước khi restore DB phải xác định dữ liệu phát
sinh sau backup; không restore đè mặc định.

Để dừng đồng bộ mà giữ dữ liệu hiện có, scale deployment/data-sync về 0.
Trigger vẫn ghi outbox để có thể tiếp tục sau. Muốn tháo bỏ hoàn toàn, dừng worker,
gỡ hai trigger `trg_sync_identity_users`/`trg_sync_identity_staff` rồi xử lý các
foreign schema/server theo dependency. Không DROP schema sở hữu bảng thật và
không xóa `/var/lib/fhub-kafka` khi chỉ rollback ứng dụng.
