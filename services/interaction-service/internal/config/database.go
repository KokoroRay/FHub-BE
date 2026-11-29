package config

import (
	"fmt"
	"log"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"gorm.io/driver/postgres"
	"gorm.io/gorm"
	"gorm.io/gorm/schema"
)

// ConnectDatabase mở kết nối PostgreSQL qua GORM, cấu hình connection pool và kiểm tra schema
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

	// Cấu hình giới hạn connection pool cho môi trường production
	sqlDB.SetMaxOpenConns(50)
	sqlDB.SetMaxIdleConns(10)
	sqlDB.SetConnMaxLifetime(time.Hour)
	sqlDB.SetConnMaxIdleTime(15 * time.Minute)

	if err := sqlDB.Ping(); err != nil {
		return nil, fmt.Errorf("failed to ping database: %w", err)
	}

	// Kiểm tra schema đã được tạo sẵn trong PostgreSQL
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

// AutoMigrate tự động đồng bộ cấu trúc các bảng domain vào cơ sở dữ liệu
func AutoMigrate(db *gorm.DB) error {
	if db == nil {
		return nil
	}
	return db.AutoMigrate(
		&domain.Badge{},
		&domain.EngagementAccount{},
		&domain.UserBadge{},
		&domain.ReputationRule{},
		&domain.EngagementTarget{},
		&domain.Vote{},
		&domain.ReputationTransaction{},
		&domain.Bookmark{},
		&domain.Follow{},
	)
}
