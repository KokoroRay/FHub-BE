package logger

import (
	"log"
)

// InitLogger initializes the application logger
func InitLogger() {
	log.Println("Logger initialized")
}

func Info(msg string) {
	log.Printf("[INFO] %s\n", msg)
}

func Warn(msg string) {
	log.Printf("[WARN] %s\n", msg)
}

func Error(msg string) {
	log.Printf("[ERROR] %s\n", msg)
}

func Fatal(msg string) {
	log.Fatalf("[FATAL] %s\n", msg)
}
