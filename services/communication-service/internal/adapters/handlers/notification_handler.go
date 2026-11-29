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
	"github.com/fhub/communication-service/pkg/auth"
)

// NotificationHandler xử lý các HTTP request liên quan đến Thông báo của Student.
type NotificationHandler struct {
	service ports.INotificationService
}

// NewNotificationHandler khởi tạo handler với dependency injection.
func NewNotificationHandler(svc ports.INotificationService) *NotificationHandler {
	return &NotificationHandler{service: svc}
}

// ─────────────────────────────────────────────────────────────────────────────
// Helper – trích xuất UserID từ JWT Bearer token hoặc header X-User-Id
// ─────────────────────────────────────────────────────────────────────────────

// extractUserID trích xuất và kiểm tra tính hợp lệ của UserID từ HTTP request.
func extractUserID(r *http.Request) (int64, bool) {
	userId, err := auth.ExtractUserIdFromRequest(r)
	if err != nil || userId <= 0 {
		return 0, false
	}
	return userId, true
}

// writeJSON ghi JSON response với status code chỉ định.
func writeJSON(w http.ResponseWriter, status int, payload interface{}) {
	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(status)
	_ = json.NewEncoder(w).Encode(payload)
}

// writeError ghi JSON error response chuẩn hoá.
func writeError(w http.ResponseWriter, status int, message string) {
	writeJSON(w, status, map[string]string{"error": message})
}

// mapServiceError chuyển đổi sentinel error thành HTTP status code tương ứng.
func mapServiceError(w http.ResponseWriter, err error) {
	switch {
	case errors.Is(err, services.ErrNotificationNotFound):
		writeError(w, http.StatusNotFound, "notification not found")
	case errors.Is(err, services.ErrMandatoryNotification):
		writeError(w, http.StatusForbidden, "mandatory notifications cannot be deleted")
	case errors.Is(err, services.ErrAccountNotFound):
		writeError(w, http.StatusNotFound, "communication account not found; please ensure your account is registered")
	default:
		writeError(w, http.StatusInternalServerError, "internal server error")
	}
}

// ─────────────────────────────────────────────────────────────────────────────
// GET /api/communication/notifications
// Query params: is_read (bool), type (string), page (int), page_size (int)
// ─────────────────────────────────────────────────────────────────────────────

// ListNotifications trả về danh sách thông báo phân trang kèm bộ lọc cho người dùng hiện tại.
func (h *NotificationHandler) ListNotifications(w http.ResponseWriter, r *http.Request) {
	userID, ok := extractUserID(r)
	if !ok {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}

	q := r.URL.Query()

	filter := ports.NotificationFilter{
		Type:       strings.TrimSpace(q.Get("type")),
		PageNumber: 1,
		PageSize:   20,
	}

	// Parse is_read
	if isReadStr := q.Get("is_read"); isReadStr != "" {
		if val, err := strconv.ParseBool(isReadStr); err == nil {
			filter.IsRead = &val
		} else {
			writeError(w, http.StatusBadRequest, "invalid is_read parameter; must be true or false")
			return
		}
	}

	// Parse page
	if pageStr := q.Get("page"); pageStr != "" {
		if page, err := strconv.Atoi(pageStr); err == nil && page > 0 {
			filter.PageNumber = page
		} else {
			writeError(w, http.StatusBadRequest, "invalid page parameter; must be a positive integer")
			return
		}
	}

	// Parse page_size
	if pageSizeStr := q.Get("page_size"); pageSizeStr != "" {
		if pageSize, err := strconv.Atoi(pageSizeStr); err == nil && pageSize > 0 && pageSize <= 100 {
			filter.PageSize = pageSize
		} else {
			writeError(w, http.StatusBadRequest, "invalid page_size parameter; must be between 1 and 100")
			return
		}
	}

	result, err := h.service.GetNotifications(r.Context(), userID, filter)
	if err != nil {
		mapServiceError(w, err)
		return
	}

	writeJSON(w, http.StatusOK, result)
}

// ─────────────────────────────────────────────────────────────────────────────
// PATCH /api/communication/notifications/{id}/read
// ─────────────────────────────────────────────────────────────────────────────

// MarkOneAsRead đánh dấu một thông báo là đã đọc và đồng bộ sự kiện tới các thiết bị khác của người dùng.
func (h *NotificationHandler) MarkOneAsRead(w http.ResponseWriter, r *http.Request) {
	userID, ok := extractUserID(r)
	if !ok {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}

	idStr := r.PathValue("id")
	notificationID, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil || notificationID <= 0 {
		writeError(w, http.StatusBadRequest, "invalid notification id")
		return
	}

	if err := h.service.MarkNotificationRead(r.Context(), userID, notificationID); err != nil {
		mapServiceError(w, err)
		return
	}

	// Đồng bộ sự kiện đã đọc tới các tab/thiết bị khác của người dùng qua WebSocket
	hub := ws.GetGlobalHub()
	evt := ws.NewEvent("NOTIFICATION_READ", map[string]interface{}{
		"notificationId": notificationID,
	})
	hub.BroadcastToUser(userID, evt)

	writeJSON(w, http.StatusOK, map[string]string{"message": "notification marked as read"})
}

// ─────────────────────────────────────────────────────────────────────────────
// PATCH /api/communication/notifications/read-all
// ─────────────────────────────────────────────────────────────────────────────

// MarkAllAsRead đánh dấu tất cả thông báo chưa đọc của người dùng là đã đọc và đồng bộ qua WebSocket.
func (h *NotificationHandler) MarkAllAsRead(w http.ResponseWriter, r *http.Request) {
	userID, ok := extractUserID(r)
	if !ok {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}

	updated, err := h.service.MarkAllNotificationsRead(r.Context(), userID)
	if err != nil {
		mapServiceError(w, err)
		return
	}

	// Đồng bộ sự kiện đã đọc tất cả tới các tab/thiết bị khác của người dùng qua WebSocket
	hub := ws.GetGlobalHub()
	evt := ws.NewEvent("NOTIFICATION_ALL_READ", map[string]interface{}{
		"updatedCount": updated,
	})
	hub.BroadcastToUser(userID, evt)

	writeJSON(w, http.StatusOK, map[string]interface{}{
		"message":       "all notifications marked as read",
		"updated_count": updated,
	})
}

// ─────────────────────────────────────────────────────────────────────────────
// DELETE /api/communication/notifications/{id}
// ─────────────────────────────────────────────────────────────────────────────

// DeleteNotification xóa một thông báo không bắt buộc và đồng bộ sự kiện xóa qua WebSocket.
func (h *NotificationHandler) DeleteNotification(w http.ResponseWriter, r *http.Request) {
	userID, ok := extractUserID(r)
	if !ok {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}

	idStr := r.PathValue("id")
	notificationID, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil || notificationID <= 0 {
		writeError(w, http.StatusBadRequest, "invalid notification id")
		return
	}

	if err := h.service.DeleteNotification(r.Context(), userID, notificationID); err != nil {
		mapServiceError(w, err)
		return
	}

	// Đồng bộ sự kiện xóa thông báo tới các thiết bị khác của người dùng qua WebSocket
	hub := ws.GetGlobalHub()
	evt := ws.NewEvent("NOTIFICATION_DELETED", map[string]interface{}{
		"notificationId": notificationID,
	})
	hub.BroadcastToUser(userID, evt)

	w.WriteHeader(http.StatusNoContent)
}

// ─────────────────────────────────────────────────────────────────────────────
// POST /api/communication/notifications
// ─────────────────────────────────────────────────────────────────────────────

// CreateNotification tạo mới một thông báo theo payload JSON gửi lên.
func (h *NotificationHandler) CreateNotification(w http.ResponseWriter, r *http.Request) {
	var req ports.CreateNotificationRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		writeError(w, http.StatusBadRequest, "invalid JSON payload")
		return
	}

	if req.RecipientUserID <= 0 {
		writeError(w, http.StatusBadRequest, "recipient_user_id must be a positive integer")
		return
	}
	if strings.TrimSpace(req.Title) == "" || strings.TrimSpace(req.Message) == "" {
		writeError(w, http.StatusBadRequest, "title and message are required")
		return
	}

	notif, err := h.service.CreateNotification(r.Context(), req)
	if err != nil {
		mapServiceError(w, err)
		return
	}

	writeJSON(w, http.StatusCreated, notif)
}
