package websocket

import (
	"encoding/json"
	"fmt"
	"time"

	"github.com/gorilla/websocket"
)

const (
	// writeWait là thời gian tối đa để ghi một tin nhắn vào connection.
	writeWait = 10 * time.Second

	// pongWait là thời gian tối đa chờ phản hồi pong từ client.
	pongWait = 60 * time.Second

	// pingPeriod là chu kỳ gửi ping định kỳ tới client (phải nhỏ hơn pongWait).
	pingPeriod = (pongWait * 9) / 10

	// maxMessageSize là kích thước tối đa cho phép của tin nhắn từ client.
	maxMessageSize = 65536
)

// Client đại diện cho một kết nối WebSocket từ người dùng.
type Client struct {
	Hub      *Hub
	Conn     *websocket.Conn
	Send     chan []byte
	UserID   int64
	Role     string
	Campus   string
	IsClosed bool
}

// ClientMessage đại diện cho payload mà client gửi lên (ví dụ: typing indicator, ping, room subscribe)
type ClientMessage struct {
	Type           string          `json:"type"`
	ConversationID int64           `json:"conversationId,omitempty"`
	RecipientID    int64           `json:"recipientId,omitempty"`
	Room           string          `json:"room,omitempty"`
	Payload        json.RawMessage `json:"payload,omitempty"`
}

// readPump nhận các thông điệp từ WebSocket connection và đẩy sang Hub.
func (c *Client) readPump() {
	defer func() {
		c.Hub.unregister <- c
		_ = c.Conn.Close()
	}()

	c.Conn.SetReadLimit(maxMessageSize)
	_ = c.Conn.SetReadDeadline(time.Now().Add(pongWait))
	c.Conn.SetPongHandler(func(string) error {
		_ = c.Conn.SetReadDeadline(time.Now().Add(pongWait))
		return nil
	})

	for {
		_, message, err := c.Conn.ReadMessage()
		if err != nil {
			break
		}

		var clientMsg ClientMessage
		if err := json.Unmarshal(message, &clientMsg); err == nil {
			switch clientMsg.Type {
			case EventHeartbeatPing:
				// Phản hồi heartbeat pong
				pongEvt := NewEvent(EventHeartbeatPong, map[string]string{"status": "ok"})
				data, _ := json.Marshal(pongEvt)
				select {
				case c.Send <- data:
				default:
				}

			case EventChatTyping:
				// Forward trạng thái gõ bàn phím tới người nhận
				if clientMsg.RecipientID > 0 {
					typingEvt := NewEvent(EventChatTyping, map[string]interface{}{
						"senderId":       c.UserID,
						"conversationId": clientMsg.ConversationID,
						"timestamp":      time.Now().UTC().Format(time.RFC3339),
					})
					c.Hub.BroadcastToUser(clientMsg.RecipientID, typingEvt)
				}

			case EventRoomSubscribe:
				if clientMsg.Room != "" {
					c.Hub.SubscribeRoom(c, clientMsg.Room)
				}

			case EventRoomUnsubscribe:
				if clientMsg.Room != "" {
					c.Hub.UnsubscribeRoom(c, clientMsg.Room)
				}

			case EventPostTyping:
				if clientMsg.Room != "" && c.UserID > 0 {
					var body struct {
						IsTyping *bool `json:"isTyping"`
					}
					isTyping := true
					if len(clientMsg.Payload) > 0 && json.Unmarshal(clientMsg.Payload, &body) == nil && body.IsTyping != nil {
						isTyping = *body.IsTyping
					}
					typingEvt := NewEvent(EventPostTyping, map[string]interface{}{
						"userId":    c.UserID,
						"room":      clientMsg.Room,
						"isTyping":  isTyping,
						"timestamp": time.Now().UTC().Format(time.RFC3339),
					})
					c.Hub.BroadcastToRoom(clientMsg.Room, typingEvt, c.UserID)
				}
			}
		}
	}
}

// writePump đẩy các thông điệp từ channel Send xuống WebSocket connection.
func (c *Client) writePump() {
	ticker := time.NewTicker(pingPeriod)
	defer func() {
		ticker.Stop()
		_ = c.Conn.Close()
	}()

	for {
		select {
		case message, ok := <-c.Send:
			_ = c.Conn.SetWriteDeadline(time.Now().Add(writeWait))
			if !ok {
				// Kênh gửi đã đóng
				_ = c.Conn.WriteMessage(websocket.CloseMessage, []byte{})
				return
			}

			// Ghi byte JSON từ channel Send xuống kết nối WebSocket tới trình duyệt
			w, err := c.Conn.NextWriter(websocket.TextMessage)
			if err != nil {
				return
			}
			_, _ = w.Write(message)

			// Gộp các tin nhắn đang chờ sẵn trong buffer để giảm tải I/O
			n := len(c.Send)
			for i := 0; i < n; i++ {
				_, _ = w.Write([]byte{'\n'})
				_, _ = w.Write(<-c.Send)
			}

			if err := w.Close(); err != nil {
				return
			}

		case <-ticker.C:
			_ = c.Conn.SetWriteDeadline(time.Now().Add(writeWait))
			if err := c.Conn.WriteMessage(websocket.PingMessage, nil); err != nil {
				return
			}
		}
	}
}

// String trả về chuỗi mô tả ngắn gọn của Client phục vụ ghi log.
func (c *Client) String() string {
	return fmt.Sprintf("Client[User:%d, Role:%s]", c.UserID, c.Role)
}
