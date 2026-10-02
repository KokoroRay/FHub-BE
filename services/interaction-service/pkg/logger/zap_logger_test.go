package logger_test

import (
	"testing"

	"github.com/fhub/interaction-service/pkg/logger"
)

func TestLoggerMethods(t *testing.T) {
	logger.InitLogger()
	logger.Info("testing info log")
	logger.Warn("testing warn log")
	logger.Error("testing error log")
}
