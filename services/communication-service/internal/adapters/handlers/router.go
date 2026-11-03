package handlers

import (
	"encoding/json"
	"net/http"

	ws "github.com/fhub/communication-service/internal/adapters/websocket"
)

func SetupRouter(
	campaignHandler *CampaignHandler,
	deliveryHandler *DeliveryHandler,
	notificationHandler *NotificationHandler,
	blockHandler *BlockHandler,
	conversationHandler *ConversationHandler,
	messageHandler *MessageHandler,
	wsHandler *ws.Handler,
) http.Handler {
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

	// ─── Real-time WebSocket & Broadcast Events ──────────────────────────────
	if wsHandler == nil {
		wsHandler = ws.NewHandler(ws.GetGlobalHub())
	}
	mux.HandleFunc("GET /api/communication/ws", wsHandler.ServeWS)
	mux.HandleFunc("POST /api/communication/internal/events", wsHandler.BroadcastInternalEvent)
	mux.HandleFunc("GET /api/communication/realtime/stats", wsHandler.GetRealtimeStats)

	if campaignHandler != nil {
		mux.HandleFunc("POST /api/communication/broadcasts", campaignHandler.CreateBroadcast)
		// Lưu ý: GET /broadcasts (list) phải đăng ký TRƯỚC GET /broadcasts/{id}
		// Go ServeMux 1.22+ ưu tiên route cụ thể hơn wildcard tự động
		mux.HandleFunc("GET /api/communication/broadcasts", campaignHandler.ListBroadcasts)
		mux.HandleFunc("GET /api/communication/broadcasts/{id}", campaignHandler.GetBroadcastDetail)
		mux.HandleFunc("PUT /api/communication/broadcasts/{id}", campaignHandler.UpdateBroadcast)
		mux.HandleFunc("DELETE /api/communication/broadcasts/{id}", campaignHandler.DeleteBroadcast)

		// Student Official Broadcasts Endpoints (FE-11 / UC19 / WBS 11.10 - 11.11)
		mux.HandleFunc("GET /api/communication/student/broadcasts", campaignHandler.ListStudentBroadcasts)
		mux.HandleFunc("GET /api/communication/student/broadcasts/{id}", campaignHandler.GetStudentBroadcastDetail)
		mux.HandleFunc("PATCH /api/communication/student/broadcasts/{id}/read", campaignHandler.MarkStudentBroadcastAsRead)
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
		mux.HandleFunc("POST /api/communication/notifications", notificationHandler.CreateNotification)
		mux.HandleFunc("PATCH /api/communication/notifications/read-all", notificationHandler.MarkAllAsRead)
		mux.HandleFunc("PATCH /api/communication/notifications/{id}/read", notificationHandler.MarkOneAsRead)
		mux.HandleFunc("DELETE /api/communication/notifications/{id}", notificationHandler.DeleteNotification)
	}

	// ─── User Blocking Management (Student - WBS 10.7, 10.8, 10.9) ─────────────
	if blockHandler != nil {
		mux.HandleFunc("GET /api/communication/blocks", blockHandler.ListBlockedUsers)
		mux.HandleFunc("POST /api/communication/blocks", blockHandler.BlockUser)
		mux.HandleFunc("DELETE /api/communication/blocks/{id}", blockHandler.UnblockUser)
	}

	// ─── Conversation Management (Student - WBS 10.1, 10.2, 10.3) ─────────────
	if conversationHandler != nil {
		mux.HandleFunc("POST /api/communication/conversations", conversationHandler.CreateConversation)
		mux.HandleFunc("GET /api/communication/conversations", conversationHandler.ListConversations)
		mux.HandleFunc("GET /api/communication/conversations/{id}", conversationHandler.GetConversationDetail)
		mux.HandleFunc("DELETE /api/communication/conversations/{id}", conversationHandler.DeleteConversation)
		mux.HandleFunc("DELETE /api/communication/conversations", conversationHandler.ClearAllConversations)
	}

	// ─── Message Management (Student - WBS 10.4, 10.5, 10.6) ──────────────────
	if messageHandler != nil {
		mux.HandleFunc("POST /api/communication/conversations/{id}/messages", messageHandler.SendMessage)
		mux.HandleFunc("GET /api/communication/conversations/{id}/messages", messageHandler.ListMessages)
		mux.HandleFunc("DELETE /api/communication/conversations/{id}/messages/{messageId}", messageHandler.DeleteMessage)
	}

	return withCORS(mux)
}

func withCORS(next http.Handler) http.Handler {
	allowedOrigins := map[string]bool{
		"https://fhub.com.vn":        true,
		"https://ops.fhub.com.vn":    true,
		"http://localhost:5173":      true,
		"http://ops.localhost:5173":  true,
		"http://localhost:3000":      true,
	}

	return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		origin := r.Header.Get("Origin")
		if allowedOrigins[origin] || (len(origin) > 12 && origin[len(origin)-12:] == ".fhub.com.vn") {
			w.Header().Set("Access-Control-Allow-Origin", origin)
			w.Header().Set("Access-Control-Allow-Credentials", "true")
			w.Header().Set("Access-Control-Allow-Methods", "GET, POST, PUT, PATCH, DELETE, OPTIONS")
			w.Header().Set("Access-Control-Allow-Headers", "Content-Type, Authorization, X-User-Id, If-Match")
		}

		if r.Method == http.MethodOptions {
			w.WriteHeader(http.StatusOK)
			return
		}

		next.ServeHTTP(w, r)
	})
}
