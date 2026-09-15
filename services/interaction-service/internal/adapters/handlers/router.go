package handlers

import (
	"encoding/json"
	"net/http"

	"github.com/fhub/interaction-service/internal/adapters/repository"
	"github.com/fhub/interaction-service/internal/core/services"
	"gorm.io/gorm"
)

func SetupRouter(db *gorm.DB) http.Handler {
	mux := http.NewServeMux()

	mux.HandleFunc("GET /health", func(w http.ResponseWriter, r *http.Request) {
		w.Header().Set("Content-Type", "application/json")
		w.WriteHeader(http.StatusOK)
		json.NewEncoder(w).Encode(map[string]string{
			"status":  "healthy",
			"service": "interaction-service",
		})
	})

	// Dependency Injection for Audit Logs
	if db != nil {
		auditRepo := repository.NewAuditLogRepository(db)
		auditService := services.NewAuditLogService(auditRepo)
		auditHandler := NewAuditLogHandler(auditService)

		// Audit Log Routes (Admin Only)
		mux.HandleFunc("GET /api/v1/audit-logs", AdminOnly(auditHandler.GetAuditLogs))
		mux.HandleFunc("GET /api/v1/audit-logs/{id}", AdminOnly(auditHandler.GetLogDetail))
		mux.HandleFunc("GET /api/v1/audit-logs/export", AdminOnly(auditHandler.ExportLogs))
		mux.HandleFunc("GET /api/v1/reports/global/export", AdminOnly(auditHandler.ExportGlobalReport))
	}

	return mux
}
