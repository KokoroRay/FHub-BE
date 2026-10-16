package handlers

import (
	"encoding/json"
	"errors"
	"net/http"
	"strconv"
	"strings"

	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/internal/core/services"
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
// Helper – trích xuất UserID từ header X-User-Id (gắn bởi API Gateway)
// ─────────────────────────────────────────────────────────────────────────────

func extractUserID(r *http.Request) (int64, bool) {
	raw := strings.TrimSpace(r.Header.Get("X-User-Id"))
	if raw == "" {
		return 0, false
	}
	id, err := strconv.ParseInt(raw, 10, 64)
	if err != nil || id <= 0 {
		return 0, false
	}
	return id, true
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

	// Phân tích tham số is_read tuỳ chọn
	if isReadStr := q.Get("is_read"); isReadStr != "" {
		val, err := strconv.ParseBool(isReadStr)
		if err != nil {
			writeError(w, http.StatusBadRequest, "invalid is_read parameter; must be true or false")
			return
		}
		filter.IsRead = &val
	}

	if pageStr := q.Get("page"); pageStr != "" {
		p, err := strconv.Atoi(pageStr)
		if err != nil || p < 1 {
			writeError(w, http.StatusBadRequest, "invalid page parameter; must be a positive integer")
			return
		}
		filter.PageNumber = p
	}

	if sizeStr := q.Get("page_size"); sizeStr != "" {
		s, err := strconv.Atoi(sizeStr)
		if err != nil || s < 1 || s > 100 {
			writeError(w, http.StatusBadRequest, "invalid page_size parameter; must be between 1 and 100")
			return
		}
		filter.PageSize = s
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

	writeJSON(w, http.StatusOK, map[string]string{"message": "notification marked as read"})
}

// ─────────────────────────────────────────────────────────────────────────────
// PATCH /api/communication/notifications/read-all
// ─────────────────────────────────────────────────────────────────────────────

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

	writeJSON(w, http.StatusOK, map[string]interface{}{
		"message":         "all notifications marked as read",
		"updated_count":   updated,
	})
}

// ─────────────────────────────────────────────────────────────────────────────
// DELETE /api/communication/notifications/{id}
// ─────────────────────────────────────────────────────────────────────────────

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

	w.WriteHeader(http.StatusNoContent)
}
