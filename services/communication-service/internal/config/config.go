package config

import (
	"os"
)

type Config struct {
	Port        string
	DatabaseURL string
	Schema      string
	Environment string
}

func LoadConfig() *Config {
	port := os.Getenv("PORT")
	if port == "" {
		port = "8080"
	}

	dbURL := os.Getenv("DATABASE_URL")
	if dbURL == "" {
		// PostgreSQL 18 default connection with user postgres, pass 123456, db postgres, search_path communication_service
		dbURL = "postgres://postgres:123456@localhost:5432/postgres?sslmode=disable&search_path=communication_service"
	}

	schema := os.Getenv("DB_SCHEMA")
	if schema == "" {
		schema = "communication_service"
	}

	env := os.Getenv("ENV")
	if env == "" {
		env = "development"
	}

	return &Config{
		Port:        port,
		DatabaseURL: dbURL,
		Schema:      schema,
		Environment: env,
	}
}
