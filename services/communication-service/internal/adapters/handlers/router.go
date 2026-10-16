package handlers

import (
	"encoding/json"
	"net/http"
)

func SetupRouter(
	campaignHandler *CampaignHandler,
	deliveryHandler *DeliveryHandler,
	notificationHandler *NotificationHandler,
) *http.ServeMux {
	mux := http.NewServeMux()

	healthHandler := func(w http.ResponseWriter, r *http.Request) {
		w.Header().Set("Content-Type", "application/json")
		w.WriteHeader(http.StatusOK)
		json.NewEncoder(w).Encode(map[string]string{
			"status":  "healthy",
			"service": "communication-service",
		})
	}

	mux.HandleFunc("GET /health", healthHandler)
	mux.HandleFunc("GET /api/health/communication", healthHandler)
	mux.HandleFunc("GET /api/communication/health", healthHandler)

	if campaignHandler != nil {
		mux.HandleFunc("POST /api/communication/broadcasts", campaignHandler.CreateBroadcast)
		mux.HandleFunc("DELETE /api/communication/broadcasts/{id}", campaignHandler.DeleteBroadcast)
	}

	if deliveryHandler != nil {
		// Endpoint dành cho Admin kích hoạt luồng xử lý thông báo
		mux.HandleFunc("POST /api/communication/admin/deliveries/process", deliveryHandler.ProcessDeliveries)
	}

	// ─── Notification Management (Student) ───────────────────────────────────
	// Lưu ý: route cụ thể hơn (read-all) phải đăng ký TRƯỚC route có path param ({id})
	// để Go ServeMux ưu tiên khớp chính xác trước khi dùng wildcard.
	if notificationHandler != nil {
		mux.HandleFunc("GET /api/communication/notifications", notificationHandler.ListNotifications)
		mux.HandleFunc("PATCH /api/communication/notifications/read-all", notificationHandler.MarkAllAsRead)
		mux.HandleFunc("PATCH /api/communication/notifications/{id}/read", notificationHandler.MarkOneAsRead)
		mux.HandleFunc("DELETE /api/communication/notifications/{id}", notificationHandler.DeleteNotification)
	}

	return mux
}
