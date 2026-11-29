package config

import (
	"fmt"
	"os"
	"strings"

	"github.com/joho/godotenv"
)

// Config lưu trữ các tham số cấu hình chạy của communication-service
type Config struct {
	Port        string
	DatabaseURL string
	Schema      string
	Environment string
}

// LoadConfig đọc cấu hình từ file .env và biến môi trường với giá trị mặc định
func LoadConfig() *Config {
	// Tìm nạp .env ở thư mục hiện tại hoặc thư mục service khi chạy từ GoLand/thư mục gốc
	_ = godotenv.Load(".env", "FHub-BE/services/communication-service/.env", "../.env", "../../.env")
	port := strings.TrimSpace(os.Getenv("PORT"))
	if port == "" {
		port = "8080"
	}

	schema := strings.TrimSpace(os.Getenv("DB_SCHEMA"))
	if schema == "" {
		schema = "Communication"
	}

	dbURL := strings.TrimSpace(os.Getenv("DATABASE_URL"))
	if dbURL == "" {
		dbHost := strings.TrimSpace(os.Getenv("DB_HOST"))
		if dbHost == "" {
			dbHost = "localhost"
		}
		dbPort := strings.TrimSpace(os.Getenv("DB_PORT"))
		if dbPort == "" {
			dbPort = "5432"
		}
		dbUser := strings.TrimSpace(os.Getenv("DB_USER"))
		if dbUser == "" {
			dbUser = strings.TrimSpace(os.Getenv("POSTGRES_USER"))
		}
		if dbUser == "" {
			dbUser = "postgres"
		}
		dbPass := strings.TrimSpace(os.Getenv("DB_PASSWORD"))
		if dbPass == "" {
			dbPass = strings.TrimSpace(os.Getenv("POSTGRES_PASSWORD"))
		}
		if dbPass == "" {
			dbPass = "123456"
		}
		dbName := strings.TrimSpace(os.Getenv("DB_NAME"))
		if dbName == "" {
			dbName = strings.TrimSpace(os.Getenv("POSTGRES_DB"))
		}
		if dbName == "" {
			dbName = "postgres"
		}
		dbURL = fmt.Sprintf("host=%s user=%s password=%s dbname=%s port=%s sslmode=disable search_path=%s",
			dbHost, dbUser, dbPass, dbName, dbPort, schema)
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
