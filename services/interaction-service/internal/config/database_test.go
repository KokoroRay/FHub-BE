package config

import (
	"os"
	"testing"
)

func TestLiveDatabaseConnectionAndMapping(t *testing.T) {
	if testing.Short() || os.Getenv("CI") != "" {
		t.Skip("Skipping live database connection test in CI or short mode")
	}
	cfg := LoadConfig()
	db, err := ConnectDatabase(cfg)
	if err != nil {
		t.Skipf("Skipping live PostgreSQL connection test (Service: interaction-service): %v", err)
		return
	}

	if err := AutoMigrate(db); err != nil {
		t.Fatalf("Failed to AutoMigrate entities for interaction-service: %v", err)
	}
	t.Logf("SUCCESS: Live PostgreSQL connection and entity mapping verified for interaction-service (Schema: %s)", cfg.Schema)
}
