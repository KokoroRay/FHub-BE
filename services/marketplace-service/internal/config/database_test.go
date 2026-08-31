package config

import (
	"testing"
)

func TestLiveDatabaseConnectionAndMapping(t *testing.T) {
	cfg := LoadConfig()
	db, err := ConnectDatabase(cfg)
	if err != nil {
		t.Fatalf("Failed to connect to PostgreSQL (Service: marketplace-service, Schema: %s): %v", cfg.Schema, err)
	}

	if err := AutoMigrate(db); err != nil {
		t.Fatalf("Failed to AutoMigrate entities for marketplace-service: %v", err)
	}
	t.Logf("SUCCESS: Live PostgreSQL connection and entity mapping verified for marketplace-service (Schema: %s)", cfg.Schema)
}
