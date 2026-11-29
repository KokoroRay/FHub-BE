package messaging

import (
	"context"
	"encoding/json"
	"fmt"
	"log"
	"os"
	"strconv"
	"strings"
	"time"

	"github.com/segmentio/kafka-go"
	"gorm.io/gorm"
)

const identityTopic = "fhub.identity-service.events.v2"
const ownerSchema = "Interaction"

// identityEvent biểu diễn cấu trúc thông điệp đồng bộ tài khoản từ identity-service qua Kafka
type identityEvent struct {
	Version  int    `json:"version"`
	Source   string `json:"source"`
	Sequence int64  `json:"sequence"`
	Kind     string `json:"kind"`
	Schema   string `json:"schema"`
	Table    string `json:"table"`
	Key      string `json:"key"`
	Deleted  bool   `json:"deleted"`
	Data     struct {
		AccountStatus string  `json:"AccountStatus"`
		DeletedAt     *string `json:"DeletedAt"`
	} `json:"data"`
}

// StartIdentityConsumer khởi tạo bảng inbox/version và chạy Kafka Consumer đồng bộ tài khoản trong nền
func StartIdentityConsumer(ctx context.Context, db *gorm.DB) error {
	bootstrap := strings.TrimSpace(os.Getenv("KAFKA_BOOTSTRAP_SERVERS"))
	if bootstrap == "" {
		return nil
	}
	if db == nil {
		return fmt.Errorf("Kafka consumer requires the service database")
	}
	// Đảm bảo hai bảng IntegrationInbox và IntegrationVersions tồn tại để chống trùng lặp và giữ thứ tự sự kiện
	for _, statement := range []string{
		`CREATE TABLE IF NOT EXISTS "Interaction"."IntegrationInbox" ("Source" text NOT NULL,"Sequence" bigint NOT NULL,"AppliedAt" timestamptz NOT NULL DEFAULT now(),PRIMARY KEY ("Source","Sequence"))`,
		`CREATE TABLE IF NOT EXISTS "Interaction"."IntegrationVersions" ("Source" text NOT NULL,"Entity" text NOT NULL,"Key" text NOT NULL,"Sequence" bigint NOT NULL,PRIMARY KEY ("Source","Entity","Key"))`,
	} {
		if err := db.WithContext(ctx).Exec(statement).Error; err != nil {
			return err
		}
	}
	go consumeIdentity(ctx, db, bootstrap)
	return nil
}

// consumeIdentity đọc liên tục thông điệp từ topic Kafka và commit offset sau khi xử lý thành công vào DB
func consumeIdentity(ctx context.Context, db *gorm.DB, bootstrap string) {
	reader := kafka.NewReader(kafka.ReaderConfig{
		Brokers: strings.Split(bootstrap, ","), Topic: identityTopic,
		GroupID: "fhub.interaction-service.v2", StartOffset: kafka.FirstOffset,
		MinBytes: 1, MaxBytes: 1e6, CommitInterval: 0,
	})
	defer reader.Close()
	log.Printf("Native Kafka identity consumer ready service=interaction-service")
	for ctx.Err() == nil {
		message, err := reader.FetchMessage(ctx)
		if err != nil {
			if ctx.Err() != nil {
				return
			}
			log.Printf("Kafka fetch retry: %v", err)
			pause(ctx)
			continue
		}
		// Thử lại đúng thông điệp hiện tại cho đến khi ghi DB và ACK Kafka đều thành công
		for ctx.Err() == nil {
			if err = applyIdentity(db.WithContext(ctx), message.Value); err == nil {
				err = reader.CommitMessages(ctx, message)
				if err == nil {
					break
				}
			}
			log.Printf("Kafka identity retry partition=%d offset=%d: %v", message.Partition, message.Offset, err)
			pause(ctx)
		}
	}
}

// applyIdentity giải mã sự kiện identity và cập nhật trạng thái IsActive vào EngagementAccounts theo cơ chế idempotent
func applyIdentity(db *gorm.DB, value []byte) error {
	var event identityEvent
	if err := json.Unmarshal(value, &event); err != nil {
		return err
	}
	if event.Version != 2 || event.Source != "identity-service" || event.Sequence <= 0 {
		return fmt.Errorf("invalid identity envelope")
	}
	if event.Kind != "entity.changed" || event.Schema != "Identity" || (event.Table != "Users" && event.Table != "Staff") {
		return nil
	}
	id, err := strconv.ParseInt(event.Key, 10, 64)
	if err != nil || id <= 0 {
		return fmt.Errorf("invalid actor id")
	}
	// interaction-service chỉ đồng bộ tài khoản bảng Users
	if ownerSchema == "Interaction" && event.Table != "Users" {
		return nil
	}
	active := !event.Deleted && event.Data.DeletedAt == nil && event.Data.AccountStatus == "ACTIVE"
	return db.Transaction(func(tx *gorm.DB) error {
		// 1. Ghi nhận sequence vào IntegrationInbox để bỏ qua thông điệp đã xử lý
		inbox := tx.Exec(`INSERT INTO "Interaction"."IntegrationInbox" ("Source","Sequence") VALUES (?,?) ON CONFLICT DO NOTHING`, event.Source, event.Sequence)
		if inbox.Error != nil {
			return inbox.Error
		}
		if inbox.RowsAffected == 0 {
			return nil
		}
		// 2. Cập nhật IntegrationVersions chỉ khi sequence mới lớn hơn phiên bản hiện tại
		version := tx.Exec(`INSERT INTO "Interaction"."IntegrationVersions" ("Source","Entity","Key","Sequence") VALUES (?,?,?,?) ON CONFLICT ("Source","Entity","Key") DO UPDATE SET "Sequence"=EXCLUDED."Sequence" WHERE "Interaction"."IntegrationVersions"."Sequence"<EXCLUDED."Sequence"`, event.Source, "Identity."+event.Table, event.Key, event.Sequence)
		if version.Error != nil {
			return version.Error
		}
		if version.RowsAffected == 0 {
			return nil
		}
		// 3. Upsert trạng thái hoạt động của tài khoản tương tác
		return tx.Exec(`INSERT INTO "Interaction"."EngagementAccounts" ("UserId","IsActive") VALUES (?,?) ON CONFLICT ("UserId") DO UPDATE SET "IsActive"=EXCLUDED."IsActive"`, id, active).Error
	})
}

// pause tạm dừng 3 giây trước khi thử lại hoặc thoát ngay nếu context bị hủy
func pause(ctx context.Context) {
	select {
	case <-ctx.Done():
	case <-time.After(3 * time.Second):
	}
}
