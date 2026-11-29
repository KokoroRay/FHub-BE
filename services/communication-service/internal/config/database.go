package config

import (
	"fmt"
	"log"
	"time"

	"github.com/fhub/communication-service/internal/core/domain"
	"gorm.io/driver/postgres"
	"gorm.io/gorm"
	"gorm.io/gorm/schema"
)

// ConnectDatabase khởi tạo kết nối PostgreSQL qua GORM, cấu hình connection pool và kiểm tra schema
func ConnectDatabase(cfg *Config) (*gorm.DB, error) {
	db, err := gorm.Open(postgres.Open(cfg.DatabaseURL), &gorm.Config{
		NamingStrategy: schema.NamingStrategy{
			TablePrefix: fmt.Sprintf("%s.", cfg.Schema),
			NoLowerCase: true,
		},
	})
	if err != nil {
		return nil, fmt.Errorf("failed to connect to PostgreSQL: %w", err)
	}

	sqlDB, err := db.DB()
	if err != nil {
		return nil, fmt.Errorf("failed to get database instance: %w", err)
	}

	// Tinh chỉnh connection pool cho môi trường chạy thực tế
	sqlDB.SetMaxOpenConns(50)
	sqlDB.SetMaxIdleConns(10)
	sqlDB.SetConnMaxLifetime(time.Hour)
	sqlDB.SetConnMaxIdleTime(15 * time.Minute)

	if err := sqlDB.Ping(); err != nil {
		return nil, fmt.Errorf("failed to ping database: %w", err)
	}

	// Kiểm tra sự tồn tại của schema riêng trước khi sử dụng
	if cfg.Schema != "" {
		var exists bool
		if err := db.Raw("SELECT EXISTS (SELECT 1 FROM pg_namespace WHERE nspname=?)", cfg.Schema).Scan(&exists).Error; err != nil {
			return nil, err
		}
		if !exists {
			return nil, fmt.Errorf("service schema %s must be provisioned by the operator", cfg.Schema)
		}
	}

	log.Printf("Successfully connected to PostgreSQL for schema: %s", cfg.Schema)
	return db, nil
}

// AutoMigrate tự động cập nhật schema bảng cho các entity domain của communication-service
func AutoMigrate(db *gorm.DB) error {
	if db == nil {
		return nil
	}
	return db.AutoMigrate(
		&domain.CommunicationAccount{},
		&domain.UserBlock{},
		&domain.NotificationCampaign{},
		&domain.Notification{},
		&domain.NotificationDelivery{},
		&domain.Conversation{},
		&domain.ConversationParticipant{},
		&domain.Message{},
	)
}
