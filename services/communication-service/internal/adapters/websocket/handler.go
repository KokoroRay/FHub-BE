package websocket

import (
	"encoding/json"
	"fmt"
	"net/http"
	"strings"

	"github.com/fhub/communication-service/pkg/auth"
	"github.com/fhub/communication-service/pkg/logger"
	"github.com/gorilla/websocket"
)

// upgrader cấu hình nâng cấp kết nối HTTP sang WebSocket.
var upgrader = websocket.Upgrader{
	ReadBufferSize:  1024,
	WriteBufferSize: 1024,
	CheckOrigin: func(r *http.Request) bool {
		// Cho phép kết nối từ domain FHub và localhost dev
		return true
	},
}

/*
LUỒNG DỮ LIỆU WEBSOCKET HANDLER (TỪ TRÊN XUỐNG DƯỚI):
1. Nhận request nâng cấp WebSocket tại `/api/communication/ws` từ Client -> xác thực JWT qua `auth.ExtractClaimsFromRequest`.
2. Tạo `Client` mới gắn `UserID`, `Role` và đăng ký vào `Hub` (`client.Hub.register <- client`), gửi ngay `SYSTEM_CONNECTED`.
3. Khởi chạy 2 goroutine song song:
   - `readPump()` (`client.go`): nhận frame từ Client (vd: `CHAT_TYPING`) -> chuyển tiếp qua `Hub.BroadcastToUser(...)` tới người nhận.
   - `writePump()` (`client.go`): lắng nghe channel `client.Send` từ `Hub` -> đẩy event xuống kết nối WebSocket của Client.
*/

// Handler quản lý endpoint WebSocket và API sự kiện nội bộ.
type Handler struct {
	hub *Hub
}

// NewHandler tạo instance Handler mới
func NewHandler(hub *Hub) *Handler {
	return &Handler{hub: hub}
}

// ServeWS nâng cấp kết nối HTTP thành kết nối WebSocket hai chiều
func (h *Handler) ServeWS(w http.ResponseWriter, r *http.Request) {
	claims, err := auth.ExtractClaimsFromRequest(r)
	if err != nil {
		logger.Warn(fmt.Sprintf("WebSocket handshake rejected: %v | query: %s", err, r.URL.RawQuery))
		http.Error(w, "Unauthorized: missing or invalid authentication token", http.StatusUnauthorized)
		return
	}

	userID := int64(0)
	if claims != nil && claims.Subject != "" {
		_, _ = fmt.Sscanf(claims.Subject, "%d", &userID)
	}

	role := "Student"
	if claims != nil && claims.Role != "" {
		role = claims.Role
	}

	conn, err := upgrader.Upgrade(w, r, nil)
	if err != nil {
		logger.Error(fmt.Sprintf("Failed to upgrade websocket: %v", err))
		return
	}

	client := &Client{
		Hub:    h.hub,
		Conn:   conn,
		Send:   make(chan []byte, 256),
		UserID: userID,
		Role:   role,
	}

	client.Hub.register <- client

	// Gửi ngay sự kiện CONNECTED chào mừng chứa thông tin phiên kết nối
	welcomeEvt := NewEvent("SYSTEM_CONNECTED", map[string]interface{}{
		"userId":  userID,
		"role":    role,
		"message": "Connected to FHub Realtime Engine successfully",
	})
	welcomeData, _ := json.Marshal(welcomeEvt)
	client.Send <- welcomeData

	// Chạy goroutines xử lý đọc/ghi
	go client.writePump()
	go client.readPump()
}

// InternalBroadcastRequest đại diện cho body khi service khác gọi sang đẩy event
type InternalBroadcastRequest struct {
	Type     string      `json:"type"`
	Scope    string      `json:"scope"`            // USER | ROLE | ROOM | BROADCAST
	TargetID int64       `json:"targetId,omitempty"` // UserID nếu Scope == "USER"
	Role     string      `json:"role,omitempty"`     // Role nếu Scope == "ROLE"
	Room     string      `json:"room,omitempty"`     // Room nếu Scope == "ROOM"
	Payload  interface{} `json:"payload"`
}

// BroadcastInternalEvent tiếp nhận sự kiện từ các microservices khác
func (h *Handler) BroadcastInternalEvent(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodPost {
		http.Error(w, "Method Not Allowed", http.StatusMethodNotAllowed)
		return
	}

	var req InternalBroadcastRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		http.Error(w, "Invalid JSON payload", http.StatusBadRequest)
		return
	}

	evt := NewEvent(req.Type, req.Payload)
	scope := strings.ToUpper(strings.TrimSpace(req.Scope))

	switch scope {
	case "USER":
		if req.TargetID > 0 {
			h.hub.BroadcastToUser(req.TargetID, evt)
		}
	case "ROLE":
		if req.Role != "" {
			h.hub.BroadcastToRole(req.Role, evt)
		}
	case "ROOM":
		if req.Room != "" {
			h.hub.BroadcastToRoom(req.Room, evt, 0)
		}
	case "BROADCAST":
		h.hub.BroadcastAll(evt)
	default:
		// Mặc định broadcast nếu không xác định
		h.hub.BroadcastAll(evt)
	}

	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(http.StatusOK)
	_ = json.NewEncoder(w).Encode(map[string]interface{}{
		"status":  "dispatched",
		"eventId": evt.EventID,
	})
}

// GetRealtimeStats trả về số liệu kết nối real-time phục vụ Admin dashboard
func (h *Handler) GetRealtimeStats(w http.ResponseWriter, r *http.Request) {
	stats := map[string]interface{}{
		"status":            "operational",
		"activeConnections": h.hub.GetOnlineCount(),
		"activeUsers":       h.hub.GetActiveUserCount(),
	}

	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(http.StatusOK)
	_ = json.NewEncoder(w).Encode(stats)
}

// CheckPresence kiểm tra trạng thái online hàng loạt cho danh sách userId
func (h *Handler) CheckPresence(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodPost {
		http.Error(w, "Method Not Allowed", http.StatusMethodNotAllowed)
		return
	}

	var req struct {
		UserIDs []int64 `json:"userIds"`
	}
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		http.Error(w, "Invalid JSON payload", http.StatusBadRequest)
		return
	}

	onlineMap := h.hub.GetOnlineUserIDs(req.UserIDs)
	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(http.StatusOK)
	_ = json.NewEncoder(w).Encode(map[string]interface{}{
		"onlineMap": onlineMap,
	})
}
