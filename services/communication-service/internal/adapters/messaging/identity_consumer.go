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
const ownerSchema = "Communication"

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

// StartIdentityConsumer runs inside this service and is given only its own GORM DB.
func StartIdentityConsumer(ctx context.Context, db *gorm.DB) error {
	bootstrap := strings.TrimSpace(os.Getenv("KAFKA_BOOTSTRAP_SERVERS"))
	if bootstrap == "" {
		return nil
	}
	if db == nil {
		return fmt.Errorf("Kafka consumer requires the service database")
	}
	for _, statement := range []string{
		`CREATE TABLE IF NOT EXISTS "Communication"."IntegrationInbox" ("Source" text NOT NULL,"Sequence" bigint NOT NULL,"AppliedAt" timestamptz NOT NULL DEFAULT now(),PRIMARY KEY ("Source","Sequence"))`,
		`CREATE TABLE IF NOT EXISTS "Communication"."IntegrationVersions" ("Source" text NOT NULL,"Entity" text NOT NULL,"Key" text NOT NULL,"Sequence" bigint NOT NULL,PRIMARY KEY ("Source","Entity","Key"))`,
	} {
		if err := db.WithContext(ctx).Exec(statement).Error; err != nil {
			return err
		}
	}
	go consumeIdentity(ctx, db, bootstrap)
	return nil
}

func consumeIdentity(ctx context.Context, db *gorm.DB, bootstrap string) {
	reader := kafka.NewReader(kafka.ReaderConfig{
		Brokers: strings.Split(bootstrap, ","), Topic: identityTopic,
		GroupID: "fhub.communication-service.v2", StartOffset: kafka.FirstOffset,
		MinBytes: 1, MaxBytes: 1e6, CommitInterval: 0,
	})
	defer reader.Close()
	log.Printf("Native Kafka identity consumer ready service=communication-service")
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
		// Stay on the exact message until local commit and Kafka ACK succeed.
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
	if ownerSchema == "Interaction" && event.Table != "Users" {
		return nil
	}
	active := !event.Deleted && event.Data.DeletedAt == nil && event.Data.AccountStatus == "ACTIVE"
	return db.Transaction(func(tx *gorm.DB) error {
		inbox := tx.Exec(`INSERT INTO "Communication"."IntegrationInbox" ("Source","Sequence") VALUES (?,?) ON CONFLICT DO NOTHING`, event.Source, event.Sequence)
		if inbox.Error != nil {
			return inbox.Error
		}
		if inbox.RowsAffected == 0 {
			return nil
		}
		version := tx.Exec(`INSERT INTO "Communication"."IntegrationVersions" ("Source","Entity","Key","Sequence") VALUES (?,?,?,?) ON CONFLICT ("Source","Entity","Key") DO UPDATE SET "Sequence"=EXCLUDED."Sequence" WHERE "Communication"."IntegrationVersions"."Sequence"<EXCLUDED."Sequence"`, event.Source, "Identity."+event.Table, event.Key, event.Sequence)
		if version.Error != nil {
			return version.Error
		}
		if version.RowsAffected == 0 {
			return nil
		}
		column := "UserId"
		if event.Table == "Staff" {
			column = "StaffId"
		}
		query := fmt.Sprintf(`INSERT INTO "Communication"."CommunicationAccounts" ("%s","IsActive") VALUES (?,?) ON CONFLICT ("%s") DO UPDATE SET "IsActive"=EXCLUDED."IsActive"`, column, column)
		return tx.Exec(query, id, active).Error
	})
}

func pause(ctx context.Context) {
	select {
	case <-ctx.Done():
	case <-time.After(3 * time.Second):
	}
}
