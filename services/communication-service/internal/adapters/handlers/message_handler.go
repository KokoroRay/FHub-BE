package handlers

import (
	"encoding/json"
	"errors"
	"net/http"
	"strconv"
	"strings"

	ws "github.com/fhub/communication-service/internal/adapters/websocket"
	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/internal/core/services"
)

/*
LUỒNG DỮ LIỆU MESSAGE HANDLER (TỪ TRÊN XUỐNG DƯỚI):
1. Nhận HTTP request từ Client/Ingress (`/api/communication/conversations/{id}/messages...`), trích xuất `userID` từ JWT/header `X-User-Id`.
2. Validate `conversationId` và JSON payload (`body` hoặc `attachment_url`).
3. Chuyển xuống `ports.IMessageService` (`message_service.go`) để kiểm tra quyền thành viên, chặn 2 chiều và lưu DB.
4. Nếu gửi/xóa thành công: đẩy sự kiện realtime (`CHAT_MESSAGE_RECEIVED` / `CHAT_MESSAGE_DELETED`) qua `ws.GetGlobalHub()` tới các kết nối WebSocket.
5. Trả JSON response (`201`/`200` hoặc lỗi qua `mapMessageError`) về lại Client.
*/

// MessageHandler xử lý các HTTP requests liên quan đến Tin nhắn trong cuộc trò chuyện.
type MessageHandler struct {
	service ports.IMessageService
}

// NewMessageHandler khởi tạo instance mới của MessageHandler.
func NewMessageHandler(svc ports.IMessageService) *MessageHandler {
	return &MessageHandler{service: svc}
}

// mapMessageError chuyển đổi lỗi nghiệp vụ tin nhắn thành mã trạng thái HTTP tương ứng.
func mapMessageError(w http.ResponseWriter, err error) {
	switch {
	case errors.Is(err, services.ErrMessageValidation):
		writeError(w, http.StatusBadRequest, "message body or attachment is required")
	case errors.Is(err, services.ErrNotParticipant):
		writeError(w, http.StatusForbidden, "you are not a participant of this conversation")
	case errors.Is(err, services.ErrUserBlocked):
		writeError(w, http.StatusForbidden, "You cannot send messages to this user.")
	case errors.Is(err, services.ErrDirectMessageDisabled):
		writeError(w, http.StatusForbidden, "Recipient has disabled direct messages.")
	case errors.Is(err, services.ErrUnauthorizedDelete):
		writeError(w, http.StatusForbidden, "you can only delete your own messages")
	case errors.Is(err, services.ErrConversationNotFound):
		writeError(w, http.StatusNotFound, "conversation not found")
	case errors.Is(err, services.ErrMessageNotFound):
		writeError(w, http.StatusNotFound, "message not found")
	case errors.Is(err, services.ErrAccountNotFound):
		writeError(w, http.StatusNotFound, "communication account not found")
	default:
		writeError(w, http.StatusInternalServerError, "internal server error")
	}
}

// ─────────────────────────────────────────────────────────────────────────────
// POST /api/communication/conversations/{id}/messages
// Body: { "body"?: string, "message_type"?: string, "attachment_url"?: string }
// ─────────────────────────────────────────────────────────────────────────────

// SendMessage xử lý yêu cầu gửi tin nhắn mới và phát sự kiện thời gian thực qua WebSocket Hub.
func (h *MessageHandler) SendMessage(w http.ResponseWriter, r *http.Request) {
	userID, ok := extractUserID(r)
	if !ok {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}

	convIDStr := r.PathValue("id")
	convID, err := strconv.ParseInt(convIDStr, 10, 64)
	if err != nil || convID <= 0 {
		writeError(w, http.StatusBadRequest, "invalid conversation id")
		return
	}

	var req ports.SendMessageRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		writeError(w, http.StatusBadRequest, "invalid JSON payload")
		return
	}

	hasBody := req.Body != nil && strings.TrimSpace(*req.Body) != ""
	hasAttachment := req.AttachmentUrl != nil && strings.TrimSpace(*req.AttachmentUrl) != ""
	if !hasBody && !hasAttachment {
		writeError(w, http.StatusBadRequest, "message body or attachment is required")
		return
	}

	// Lưu tin nhắn vào PostgreSQL qua service (kiểm tra thành viên, chặn 2 chiều, AllowDirectMessages)
	msg, err := h.service.SendMessage(r.Context(), userID, convID, req)
	if err != nil {
		mapMessageError(w, err)
		return
	}

	// Phát sự kiện tin nhắn mới theo thời gian thực qua WebSocket Hub tới các client đang kết nối
	hub := ws.GetGlobalHub()
	evt := ws.NewEvent(ws.EventChatMessageReceived, map[string]interface{}{
		"conversationId": convID,
		"message":        msg,
		"senderId":       userID,
	})
	// Đẩy JSON event vào channel h.broadcast -> Hub.Run() phân phối tới từng client.Send -> writePump()
	hub.BroadcastAll(evt)

	writeJSON(w, http.StatusCreated, msg)
}

// ─────────────────────────────────────────────────────────────────────────────
// GET /api/communication/conversations/{id}/messages
// Query params: page (int), page_size (int)
// ─────────────────────────────────────────────────────────────────────────────

// ListMessages trả về danh sách phân trang tin nhắn trong một cuộc trò chuyện.
func (h *MessageHandler) ListMessages(w http.ResponseWriter, r *http.Request) {
	userID, ok := extractUserID(r)
	if !ok {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}

	convIDStr := r.PathValue("id")
	convID, err := strconv.ParseInt(convIDStr, 10, 64)
	if err != nil || convID <= 0 {
		writeError(w, http.StatusBadRequest, "invalid conversation id")
		return
	}

	page := 1
	pageSize := 50
	q := r.URL.Query()

	if pStr := q.Get("page"); pStr != "" {
		if p, err := strconv.Atoi(pStr); err == nil && p > 0 {
			page = p
		} else {
			writeError(w, http.StatusBadRequest, "invalid page parameter; must be a positive integer")
			return
		}
	}

	if psStr := q.Get("page_size"); psStr != "" {
		if ps, err := strconv.Atoi(psStr); err == nil && ps > 0 && ps <= 100 {
			pageSize = ps
		} else {
			writeError(w, http.StatusBadRequest, "invalid page_size parameter; must be between 1 and 100")
			return
		}
	}

	result, err := h.service.ListMessages(r.Context(), userID, convID, page, pageSize)
	if err != nil {
		mapMessageError(w, err)
		return
	}

	writeJSON(w, http.StatusOK, result)
}

// ─────────────────────────────────────────────────────────────────────────────
// DELETE /api/communication/conversations/{id}/messages/{messageId}
// ─────────────────────────────────────────────────────────────────────────────

// DeleteMessage thu hồi tin nhắn của người gửi và phát sự kiện cập nhật qua WebSocket Hub.
func (h *MessageHandler) DeleteMessage(w http.ResponseWriter, r *http.Request) {
	userID, ok := extractUserID(r)
	if !ok {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}

	convIDStr := r.PathValue("id")
	convID, err := strconv.ParseInt(convIDStr, 10, 64)
	if err != nil || convID <= 0 {
		writeError(w, http.StatusBadRequest, "invalid conversation id")
		return
	}

	msgIDStr := r.PathValue("messageId")
	msgID, err := strconv.ParseInt(msgIDStr, 10, 64)
	if err != nil || msgID <= 0 {
		writeError(w, http.StatusBadRequest, "invalid message id")
		return
	}

	if err := h.service.DeleteMessage(r.Context(), userID, convID, msgID); err != nil {
		mapMessageError(w, err)
		return
	}

	// Phát sự kiện thu hồi tin nhắn theo thời gian thực qua WebSocket Hub
	hub := ws.GetGlobalHub()
	evt := ws.NewEvent("CHAT_MESSAGE_DELETED", map[string]interface{}{
		"conversationId": convID,
		"messageId":      msgID,
	})
	hub.BroadcastAll(evt)

	writeJSON(w, http.StatusOK, map[string]string{
		"message": "Message deleted successfully.",
	})
}
