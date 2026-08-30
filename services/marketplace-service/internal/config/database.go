package config

import (
	"database/sql"
	"fmt"
)

// ConnectDatabase returns a connection pool or placeholder DB connection
func ConnectDatabase(cfg *Config) (*sql.DB, error) {
	fmt.Printf("Connecting to database: %s\n", cfg.Environment)
	return nil, nil
}
