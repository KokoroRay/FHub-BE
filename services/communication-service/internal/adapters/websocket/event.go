package websocket

import "time"

// Hằng số các loại sự kiện thời gian thực truyền qua WebSocket
const (
	EventNotificationNew        = "NOTIFICATION_NEW"
	EventChatMessageReceived    = "CHAT_MESSAGE_RECEIVED"
	EventChatMessageSent        = "CHAT_MESSAGE_SENT"
	EventChatTyping             = "CHAT_TYPING"
	EventChatMessageRead        = "MESSAGE_READ"
	EventModerationNewReport    = "MODERATION_NEW_REPORT"
	EventReportResolvedSync     = "REPORT_RESOLVED_SYNC"
	EventVerificationNewRequest = "VERIFICATION_NEW_REQUEST"
	EventTicketUpdated          = "TICKET_UPDATED"
	EventTicketReplied          = "TICKET_REPLIED"
	EventBroadcastAlert         = "OFFICIAL_BROADCAST_ALERT"
	EventContentInteraction     = "CONTENT_INTERACTION"
	EventDashboardPulse         = "ADMIN_DASHBOARD_PULSE"
	EventAuditLogAppended       = "AUDIT_LOG_APPENDED"
	EventHeartbeatPing          = "HEARTBEAT_PING"
	EventHeartbeatPong          = "HEARTBEAT_PONG"
	EventPresenceUpdate         = "PRESENCE_UPDATE"
	EventRoomSubscribe          = "ROOM_SUBSCRIBE"
	EventRoomUnsubscribe        = "ROOM_UNSUBSCRIBE"
	EventPostTyping             = "POST_TYPING"
	EventPostLiveUpdate         = "POST_LIVE_UPDATE"
)

// Event định nghĩa cấu trúc gói tin chuẩn truyền qua WebSocket và Redis Event Bus.
type Event struct {
	EventID   string      `json:"eventId"`
	Type      string      `json:"type"`
	Scope     string      `json:"scope,omitempty"`  // USER | ROLE | BROADCAST
	Target    string      `json:"target,omitempty"` // e.g. "user:10", "role:Community Moderator"
	Timestamp string      `json:"timestamp"`
	Payload   interface{} `json:"payload"`
}

// NewEvent tạo một Event mới với timestamp hiện tại.
func NewEvent(eventType string, payload interface{}) Event {
	return Event{
		EventID:   GenerateEventID(),
		Type:      eventType,
		Timestamp: time.Now().UTC().Format(time.RFC3339),
		Payload:   payload,
	}
}

// GenerateEventID tạo định danh duy nhất cho event.
func GenerateEventID() string {
	return "evt_" + time.Now().Format("20060102150405.000000000")
}
