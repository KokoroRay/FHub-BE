package config

import (
	"fmt"
	"log"

	"github.com/fhub/interaction-service/internal/core/domain"
	"gorm.io/driver/postgres"
	"gorm.io/gorm"
	"gorm.io/gorm/schema"
)

// ConnectDatabase initializes GORM PostgreSQL connection scoped to the service schema
func ConnectDatabase(cfg *Config) (*gorm.DB, error) {
	db, err := gorm.Open(postgres.Open(cfg.DatabaseURL), &gorm.Config{
		NamingStrategy: schema.NamingStrategy{
			TablePrefix: fmt.Sprintf("%s.", cfg.Schema),
		},
	})
	if err != nil {
		return nil, fmt.Errorf("failed to connect to PostgreSQL: %w", err)
	}

	log.Printf("Successfully connected to PostgreSQL for schema: %s", cfg.Schema)
	return db, nil
}

// AutoMigrate automatically creates and updates database tables for domain entities
func AutoMigrate(db *gorm.DB) error {
	if db == nil {
		return nil
	}
	return db.AutoMigrate(&domain.Vote{}, &domain.Bookmark{}, &domain.KarmaRule{})
}
