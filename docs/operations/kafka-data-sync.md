# Kafka: mỗi service tự xử lý event và DB của mình

## Kiến trúc

```text
Request -> Service A -> transaction DB A: dữ liệu + IntegrationOutbox
                    -> producer trong A -> Kafka
Kafka -> consumer trong B -> transaction DB B: IntegrationInbox + dữ liệu B
      -> consumer trong C -> transaction DB C: IntegrationInbox + dữ liệu C
```

Không có worker `data-sync`, CDC trigger, FDW hoặc kết nối DB của service khác
trong ứng dụng. `shared/FHub.Messaging` là thư viện dùng trong process của các
service .NET, không phải một service/deployment riêng.

Event được tạo từ code xử lý request/SaveChanges. Outbox trong schema của bên phát
giữ event cùng transaction với thay đổi entity; producer chỉ đánh dấu đã gửi sau
Kafka ACK. Consumer chỉ commit offset sau transaction trên DB của chính nó.
Inbox chống xử lý trùng; version theo entity ngăn event cũ ghi đè trạng thái mới.
Nếu consumer gặp lỗi, nó thử lại cùng record thay vì bỏ qua. Vận chuyển at-least-once,
không phải transaction phân tán giữa các DB.

Thay đổi trực tiếp bằng SQL ngoài service **không tự phát event**. Khi sửa dữ liệu,
dùng API của service sở hữu; trường hợp migration cần phát lại snapshot từ chính
service sở hữu và có kế hoạch đối soát.

## Các luồng

| Service phát | Event | Service nhận và tự ghi DB |
| --- | --- | --- |
| Identity | Users/Staff changed, profile.requested | Profile, Governance, Interaction, Communication |
| Profile | UserProfiles changed | Identity/Governance cập nhật bản chiếu đọc |
| Content | Entity changed | Governance cập nhật bản chiếu nội dung; Taxonomy cập nhật bản chiếu ContentTags |
| Governance | content.moderation.requested | Content thực hiện ẩn/hiện, khóa/mở hoặc ghim/bỏ ghim |
| Taxonomy | tags.merged | Content remap ContentTags; Profile remap MutedTags |

Bản chiếu ở schema của bên nhận, ví dụ `Governance.Read_Content_Questions`,
`Identity.Read_Profile_UserProfiles`. Chúng không có foreign table hay quyền ghi
ngược bảng gốc. API kiểm duyệt thông báo yêu cầu được tiếp nhận; thay đổi hiển thị
sau khi consumer xử lý. Merge tag trả `crossServiceSyncPending=true`; số lượng
cập nhật bên nhận không phải xác nhận hoàn tất khi trả response.

Topic: `fhub.<service-name>.events.v2` cho Identity, Profile, Governance, Content,
Taxonomy. Consumer group độc lập: `fhub.<service-name>.v2` cho cả 7 service.
Broker nội bộ: `kafka.backend.svc.cluster.local:9092`.

Contract version 2 gồm source, sequence, kind, schema/table/key, dữ liệu public và
metadata cột cho bản chiếu. Không xuất password hash, secret MFA, token hay lịch sử
đăng nhập. Bootstrap ban đầu chạy một lần trong từng service sở hữu. Không có
vòng quét DB của service khác hoặc đồng bộ hai chiều toàn bộ bảng.

## Cô lập DB

- LXC 101 `10.10.10.51`: Identity, Profile, Governance.
- LXC 103 `10.10.10.53`: Taxonomy, Content, Interaction, Communication.
- Mỗi service dùng role `fhub_<name>_service`, chỉ sở hữu schema của mình.
- Credential ở Secret `fhub-<name>-db`, khóa `username`, `password`.
- Mỗi container chỉ nhận credential của service đó; không có superuser, CREATEDB,
  CREATEROLE hoặc USAGE trên schema service khác.
- Không ghi password vào Git. Role/Secret được cấp một lần bởi operator; CI/CD
  không tạo lại hoặc reset password ở mỗi lần deploy.
- Seeder Identity chỉ tạo tài khoản còn thiếu, không reset password, trạng thái,
  lockout, vai trò hay MFA của tài khoản đã tồn tại khi rollout.

Cụm mới cần operator tạo 7 schema/role, chuyển ownership bảng/sequence đúng service
và tạo 7 Secret trước khi deploy. Migration sau này dùng role của service sở hữu.
Nếu operator tạo bảng bằng admin, chuyển ownership về service trước khi sử dụng.

## CI/CD

- `native-events-tests.yml`: PostgreSQL 15 riêng cho kiểm thử transaction, outbox,
  inbox, bản chiếu, receiving handler và bảo toàn tài khoản khi seeding.
- `scripts/check-service-boundaries.py` chặn SQL tham chiếu schema khác, FDW,
  credential DB chéo và folder worker trung tâm.
- Build đúng 7 image. .NET dùng context gốc để đưa thư viện shared vào image;
  Go giữ context riêng của từng service. Image được pin theo SHA.
- Kafka/topic phải sẵn sàng trước khi rollout service.
- Cả 7 service phải rollout thành công trước khi xóa deployment cũ `data-sync`.
- Job `07-retire-central-sync.yaml` gỡ trigger, bảng Sync, foreign server/table
  metadata và schema liên kết cũ; không xóa dữ liệu tại DB sở hữu.
- Job gỡ bỏ là migration quản trị dùng admin credential, không phải runtime đồng bộ.

## Vận hành

```sh
kubectl get pods -n backend
kubectl logs deployment/identity-service -n backend --tail=60
kubectl logs deployment/content-service -n backend --tail=60
kubectl exec kafka-0 -n backend -- /opt/kafka/bin/kafka-consumer-groups.sh \
  --bootstrap-server localhost:9092 --all-groups --describe
```

Với login của từng service, kiểm tra các bảng trong schema sở hữu:

```sql
SELECT current_user;
SELECT count(*) FROM "<Schema>"."IntegrationOutbox" WHERE "PublishedAt" IS NULL;
SELECT count(*) FROM "<Schema>"."IntegrationInbox";
SELECT * FROM "<Schema>"."IntegrationVersions";
```

Interaction/Communication chỉ cần inbox/version cho luồng Identity hiện tại.
Theo dõi retry, backlog, lag và dung lượng event tables. Không xóa inbox/version
để dọn dung lượng vì chúng bảo vệ chống replay cũ. Không reset offset/purge event
khi chưa đối soát.

Kafka hiện có một broker, lưu tại `/var/lib/fhub-kafka` trên worker, chưa có HA.
Giữ outbox để replay nếu broker mất ổ hoặc consumer dừng quá retention. Replay
theo service nguồn, không dùng worker có credential đến nhiều DB.

## Chuyển đổi và backup

Backup trước chuyển đổi nằm trên Bastion `100.69.92.109`, thư mục
`/root/fhub-backups/native-events-20261030/`: hai custom dump và
`backend-before.yaml` có Secret, chỉ root đọc.

Đã kiểm tra bằng HTTP tạo/suspend/activate/delete user/staff; Content cập nhật
Governance qua event; Governance gửi yêu cầu kiểm duyệt về Content; Taxonomy
merge tag đến Content/Profile. Login mỗi service bị từ chối khi truy cập schema
khác. Dọn các hàng thử theo ID riêng; giữ version/inbox và Kafka log theo retention.

Rollback phải đồng bộ code, quyền DB và event version. Không quay lại image cũ
dùng SQL liên schema sau khi gỡ FDW. Không restore đè DB nếu chưa đánh giá dữ liệu
phát sinh sau backup.
