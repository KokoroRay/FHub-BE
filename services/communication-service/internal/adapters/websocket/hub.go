package websocket

import (
	"encoding/json"
	"fmt"
	"sync"

	"github.com/fhub/communication-service/pkg/logger"
)

/*
LUỒNG DỮ LIỆU WEBSOCKET HUB (TỪ TRÊN XUỐNG DƯỚI):
1. Nhận đăng ký/hủy kết nối `Client` qua channel `register` / `unregister` và quản lý map `userClients[UserID]` (1 user nhiều tab/thiết bị).
2. Nhận event từ:
   - `MessageHandler` (`BroadcastAll` khi có `CHAT_MESSAGE_RECEIVED` / `CHAT_MESSAGE_DELETED`).
   - `Client.readPump` (`BroadcastToUser` khi có `CHAT_TYPING` gửi riêng tới `RecipientID`).
   - Internal HTTP API (`BroadcastInternalEvent` từ các microservice khác).
3. Đẩy byte JSON vào channel `client.Send` để `writePump` gửi xuống từng Client đang online.
*/

// Hub duy trì tập hợp các kết nối WebSocket đang hoạt động và điều phối
// việc gửi thông điệp tới cá nhân, role, hoặc toàn hệ thống.
type Hub struct {
	// Danh sách tất cả client
	clients map[*Client]bool

	// Ánh xạ UserID -> danh sách Client (một user có thể mở nhiều tab/thiết bị)
	userClients map[int64]map[*Client]bool

	// Ánh xạ Role -> danh sách Client (Admin, Community Moderator, Staff, Student)
	roleClients map[string]map[*Client]bool

	// Inbound channel đăng ký kết nối
	register chan *Client

	// Inbound channel huỷ đăng ký
	unregister chan *Client

	// Channel broadcast toàn hệ thống
	broadcast chan []byte

	// Mutex bảo vệ trạng thái nội bộ
	mu sync.RWMutex
}

var globalHub *Hub
var once sync.Once

// GetGlobalHub trả về singleton instance của Hub để dùng chung qua các handlers
func GetGlobalHub() *Hub {
	once.Do(func() {
		globalHub = NewHub()
		go globalHub.Run()
	})
	return globalHub
}

// NewHub tạo một Hub mới
func NewHub() *Hub {
	return &Hub{
		clients:     make(map[*Client]bool),
		userClients: make(map[int64]map[*Client]bool),
		roleClients: make(map[string]map[*Client]bool),
		register:    make(chan *Client),
		unregister:  make(chan *Client),
		broadcast:   make(chan []byte, 256),
	}
}

// Run lắng nghe các sự kiện đăng ký, huỷ đăng ký và broadcast
func (h *Hub) Run() {
	for {
		select {
		case client := <-h.register:
			h.mu.Lock()
			h.clients[client] = true

			// Đăng ký theo UserID
			if client.UserID > 0 {
				if h.userClients[client.UserID] == nil {
					h.userClients[client.UserID] = make(map[*Client]bool)
				}
				h.userClients[client.UserID][client] = true
			}

			// Đăng ký theo Role
			if client.Role != "" {
				if h.roleClients[client.Role] == nil {
					h.roleClients[client.Role] = make(map[*Client]bool)
				}
				h.roleClients[client.Role][client] = true
			}
			h.mu.Unlock()

			logger.Info(fmt.Sprintf("WebSocket connected: %s | Total active: %d", client.String(), len(h.clients)))

		case client := <-h.unregister:
			h.mu.Lock()
			if _, ok := h.clients[client]; ok {
				delete(h.clients, client)
				close(client.Send)

				// Xoá khỏi userClients
				if client.UserID > 0 && h.userClients[client.UserID] != nil {
					delete(h.userClients[client.UserID], client)
					if len(h.userClients[client.UserID]) == 0 {
						delete(h.userClients, client.UserID)
					}
				}

				// Xoá khỏi roleClients
				if client.Role != "" && h.roleClients[client.Role] != nil {
					delete(h.roleClients[client.Role], client)
					if len(h.roleClients[client.Role]) == 0 {
						delete(h.roleClients, client.Role)
					}
				}
				logger.Info(fmt.Sprintf("WebSocket disconnected: %s | Total active: %d", client.String(), len(h.clients)))
			}
			h.mu.Unlock()

		// Nhận sự kiện broadcast chung (vd: CHAT_MESSAGE_RECEIVED) và đẩy vào channel Send của từng client
		case message := <-h.broadcast:
			h.mu.RLock()
			for client := range h.clients {
				select {
				case client.Send <- message:
				default:
					close(client.Send)
					delete(h.clients, client)
				}
			}
			h.mu.RUnlock()
		}
	}
}

// BroadcastToUser gửi sự kiện tới tất cả kết nối của một UserID cụ thể
func (h *Hub) BroadcastToUser(userID int64, event Event) {
	event.Scope = "USER"
	event.Target = fmt.Sprintf("user:%d", userID)
	data, err := json.Marshal(event)
	if err != nil {
		logger.Error(fmt.Sprintf("Failed to marshal user event: %v", err))
		return
	}

	h.mu.RLock()
	defer h.mu.RUnlock()

	clients, exists := h.userClients[userID]
	if !exists || len(clients) == 0 {
		return
	}

	for client := range clients {
		select {
		case client.Send <- data:
		default:
			// Bỏ qua nếu bộ đệm gửi của client đã đầy
		}
	}
}

// BroadcastToRole gửi sự kiện tới tất cả người dùng thuộc một Role (e.g. Admin, Community Moderator, Staff)
func (h *Hub) BroadcastToRole(role string, event Event) {
	event.Scope = "ROLE"
	event.Target = fmt.Sprintf("role:%s", role)
	data, err := json.Marshal(event)
	if err != nil {
		logger.Error(fmt.Sprintf("Failed to marshal role event: %v", err))
		return
	}

	h.mu.RLock()
	defer h.mu.RUnlock()

	clients, exists := h.roleClients[role]
	if !exists || len(clients) == 0 {
		return
	}

	for client := range clients {
		select {
		case client.Send <- data:
		default:
		}
	}
}

// BroadcastAll gửi sự kiện tới tất cả mọi kết nối hiện tại
func (h *Hub) BroadcastAll(event Event) {
	event.Scope = "BROADCAST"
	event.Target = "all"
	data, err := json.Marshal(event)
	if err != nil {
		logger.Error(fmt.Sprintf("Failed to marshal broadcast event: %v", err))
		return
	}

	h.broadcast <- data
}

// GetOnlineCount trả về số lượng kết nối đang mở
func (h *Hub) GetOnlineCount() int {
	h.mu.RLock()
	defer h.mu.RUnlock()
	return len(h.clients)
}

// GetActiveUserCount trả về số lượng người dùng duy nhất đang trực tuyến
func (h *Hub) GetActiveUserCount() int {
	h.mu.RLock()
	defer h.mu.RUnlock()
	return len(h.userClients)
}
