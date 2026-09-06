package config

import (
	"testing"
)

func TestLiveDatabaseConnectionAndMapping(t *testing.T) {
	if testing.Short() {
		t.Skip("Skipping live database connection test in short mode")
	}
	cfg := LoadConfig()
	db, err := ConnectDatabase(cfg)
	if err != nil {
		t.Skipf("Skipping live PostgreSQL connection test (Service: storage-service): %v", err)
		return
	}

	if err := AutoMigrate(db); err != nil {
		t.Fatalf("Failed to AutoMigrate entities for storage-service: %v", err)
	}
	t.Logf("SUCCESS: Live PostgreSQL connection and entity mapping verified for storage-service (Schema: %s)", cfg.Schema)
}
