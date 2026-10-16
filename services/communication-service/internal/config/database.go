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

	// Production connection pool tuning
	sqlDB.SetMaxOpenConns(50)
	sqlDB.SetMaxIdleConns(10)
	sqlDB.SetConnMaxLifetime(time.Hour)
	sqlDB.SetConnMaxIdleTime(15 * time.Minute)

	if err := sqlDB.Ping(); err != nil {
		return nil, fmt.Errorf("failed to ping database: %w", err)
	}

	if cfg.Schema != "" {
		if err := db.Exec(fmt.Sprintf(`CREATE SCHEMA IF NOT EXISTS "%s";`, cfg.Schema)).Error; err != nil {
			log.Printf("Warning: failed to create schema %s: %v", cfg.Schema, err)
		}
	}

	log.Printf("Successfully connected to PostgreSQL for schema: %s", cfg.Schema)
	return db, nil
}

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
