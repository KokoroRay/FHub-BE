package config

import (
	"fmt"
	"os"

	"github.com/joho/godotenv"
)

type Config struct {
	Port        string
	DatabaseURL string
	Schema      string
	Environment string
}

func LoadConfig() *Config {
	// Tìm nạp .env ở thư mục hiện tại hoặc thư mục service khi chạy từ GoLand/thư mục gốc
	_ = godotenv.Load(".env", "FHub-BE/services/communication-service/.env", "../.env", "../../.env")
	port := os.Getenv("PORT")
	if port == "" {
		port = "8080"
	}

	schema := os.Getenv("DB_SCHEMA")
	if schema == "" {
		schema = "Communication"
	}

	dbURL := os.Getenv("DATABASE_URL")
	if dbURL == "" {
		dbHost := os.Getenv("DB_HOST")
		if dbHost == "" {
			dbHost = "localhost"
		}
		dbPort := os.Getenv("DB_PORT")
		if dbPort == "" {
			dbPort = "5432"
		}
		dbUser := os.Getenv("DB_USER")
		if dbUser == "" {
			dbUser = os.Getenv("POSTGRES_USER")
		}
		if dbUser == "" {
			dbUser = "postgres"
		}
		dbPass := os.Getenv("DB_PASSWORD")
		if dbPass == "" {
			dbPass = os.Getenv("POSTGRES_PASSWORD")
		}
		if dbPass == "" {
			dbPass = "123456"
		}
		dbName := os.Getenv("DB_NAME")
		if dbName == "" {
			dbName = os.Getenv("POSTGRES_DB")
		}
		if dbName == "" {
			dbName = "fhub_db"
		}
		dbURL = fmt.Sprintf("postgres://%s:%s@%s:%s/%s?sslmode=disable&search_path=%s", dbUser, dbPass, dbHost, dbPort, dbName, schema)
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
