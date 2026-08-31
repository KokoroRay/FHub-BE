package config

import (
	"testing"
)

func TestLiveDatabaseConnectionAndMapping(t *testing.T) {
	cfg := LoadConfig()
	db, err := ConnectDatabase(cfg)
	if err != nil {
		t.Fatalf("Failed to connect to PostgreSQL (Service: communication-service, Schema: %s): %v", cfg.Schema, err)
	}

	if err := AutoMigrate(db); err != nil {
		t.Fatalf("Failed to AutoMigrate entities for communication-service: %v", err)
	}
	t.Logf("SUCCESS: Live PostgreSQL connection and entity mapping verified for communication-service (Schema: %s)", cfg.Schema)
}
