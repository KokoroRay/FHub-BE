package logger

import (
	"log"
)

// InitLogger khởi tạo logger cho ứng dụng
func InitLogger() {
	log.Println("Logger initialized")
}

// Info ghi log mức thông tin
func Info(msg string) {
	log.Printf("[INFO] %s\n", msg)
}

// Warn ghi log mức cảnh báo
func Warn(msg string) {
	log.Printf("[WARN] %s\n", msg)
}

// Error ghi log mức lỗi
func Error(msg string) {
	log.Printf("[ERROR] %s\n", msg)
}

// Fatal ghi log lỗi nghiêm trọng và thoát tiến trình
func Fatal(msg string) {
	log.Fatalf("[FATAL] %s\n", msg)
}
