package handlers

import (
	"encoding/json"
	"errors"
	"net/http"
	"strconv"

	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/internal/core/services"
)

/*
LUỒNG DỮ LIỆU CONVERSATION HANDLER (TỪ TRÊN XUỐNG DƯỚI):
1. Nhận HTTP request từ Client/Ingress (`/api/communication/conversations...`), trích xuất `userID` từ JWT/header `X-User-Id`.
2. Parse & kiểm tra tham số (path/query/JSON body).
3. Chuyển tiếp xuống tầng Service (`ports.IConversationService` -> `conversation_service.go`) để xử lý nghiệp vụ & truy vấn DB.
4. Nhận kết quả (hoặc map lỗi qua `mapConversationError`) và trả JSON response về lại Client.
*/

// ConversationHandler xử lý các HTTP requests liên quan đến Cuộc trò chuyện (Conversation).
type ConversationHandler struct {
	service ports.IConversationService
}

// NewConversationHandler khởi tạo instance mới của ConversationHandler.
func NewConversationHandler(svc ports.IConversationService) *ConversationHandler {
	return &ConversationHandler{service: svc}
}

// mapConversationError chuyển đổi lỗi nghiệp vụ cuộc hội thoại thành mã trạng thái HTTP tương ứng.
func mapConversationError(w http.ResponseWriter, err error) {
	switch {
	case errors.Is(err, services.ErrCannotMessageSelf):
		writeError(w, http.StatusBadRequest, "cannot create conversation with yourself")
	case errors.Is(err, services.ErrTargetNotFound):
		writeError(w, http.StatusNotFound, "target user or account not found")
	case errors.Is(err, services.ErrUserBlocked):
		writeError(w, http.StatusForbidden, "You cannot send messages to this user.")
	case errors.Is(err, services.ErrDirectMessageDisabled):
		writeError(w, http.StatusForbidden, "Recipient has disabled direct messages.")
	case errors.Is(err, services.ErrNotParticipant):
		writeError(w, http.StatusForbidden, "you are not a participant of this conversation")
	case errors.Is(err, services.ErrConversationNotFound):
		writeError(w, http.StatusNotFound, "conversation not found")
	case errors.Is(err, services.ErrAccountNotFound):
		writeError(w, http.StatusNotFound, "communication account not found")
	default:
		writeError(w, http.StatusInternalServerError, "internal server error")
	}
}

// ─────────────────────────────────────────────────────────────────────────────
// POST /api/communication/conversations
// Body: { "target_account_id"?: int, "target_user_id"?: int }
// ─────────────────────────────────────────────────────────────────────────────

// CreateConversation tạo hoặc lấy lại cuộc trò chuyện trực tiếp 1-1 với tài khoản mục tiêu.
func (h *ConversationHandler) CreateConversation(w http.ResponseWriter, r *http.Request) {
	userID, ok := extractUserID(r)
	if !ok {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}

	var req ports.CreateConversationRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		writeError(w, http.StatusBadRequest, "invalid JSON payload")
		return
	}

	if (req.TargetAccountId == nil || *req.TargetAccountId <= 0) &&
		(req.TargetUserId == nil || *req.TargetUserId <= 0) {
		writeError(w, http.StatusBadRequest, "target_account_id or target_user_id is required")
		return
	}

	conv, err := h.service.CreateConversation(r.Context(), userID, req)
	if err != nil {
		mapConversationError(w, err)
		return
	}

	writeJSON(w, http.StatusCreated, conv)
}

// ─────────────────────────────────────────────────────────────────────────────
// GET /api/communication/conversations
// Query params: page (int), page_size (int)
// ─────────────────────────────────────────────────────────────────────────────

// ListConversations trả về danh sách phân trang các cuộc trò chuyện của người dùng hiện tại.
func (h *ConversationHandler) ListConversations(w http.ResponseWriter, r *http.Request) {
	userID, ok := extractUserID(r)
	if !ok {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}

	page := 1
	pageSize := 20
	q := r.URL.Query()

	if pStr := q.Get("page"); pStr != "" {
		if p, err := strconv.Atoi(pStr); err == nil && p > 0 {
			page = p
		} else {
			writeError(w, http.StatusBadRequest, "invalid page parameter; must be a positive integer")
			return
		}
	}

	if sStr := q.Get("page_size"); sStr != "" {
		if s, err := strconv.Atoi(sStr); err == nil && s > 0 && s <= 100 {
			pageSize = s
		} else {
			writeError(w, http.StatusBadRequest, "invalid page_size parameter; must be between 1 and 100")
			return
		}
	}

	result, err := h.service.ListConversations(r.Context(), userID, page, pageSize)
	if err != nil {
		mapConversationError(w, err)
		return
	}

	writeJSON(w, http.StatusOK, result)
}

// ─────────────────────────────────────────────────────────────────────────────
// GET /api/communication/conversations/{id}
// ─────────────────────────────────────────────────────────────────────────────

// GetConversationDetail trả về thông tin chi tiết một cuộc trò chuyện cùng danh sách thành viên.
func (h *ConversationHandler) GetConversationDetail(w http.ResponseWriter, r *http.Request) {
	userID, ok := extractUserID(r)
	if !ok {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}

	idStr := r.PathValue("id")
	convID, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil || convID <= 0 {
		writeError(w, http.StatusBadRequest, "invalid conversation id")
		return
	}

	detail, err := h.service.GetConversationDetail(r.Context(), userID, convID)
	if err != nil {
		mapConversationError(w, err)
		return
	}

	writeJSON(w, http.StatusOK, detail)
}
// DeleteConversation ẩn một cuộc trò chuyện khỏi danh sách của người dùng hiện tại.
func (h *ConversationHandler) DeleteConversation(w http.ResponseWriter, r *http.Request) {
	userID, ok := extractUserID(r)
	if !ok {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}

	idStr := r.PathValue("id")
	convID, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil || convID <= 0 {
		writeError(w, http.StatusBadRequest, "invalid conversation id")
		return
	}

	if err := h.service.DeleteConversation(r.Context(), userID, convID); err != nil {
		mapConversationError(w, err)
		return
	}

	writeJSON(w, http.StatusOK, map[string]interface{}{
		"success": true,
		"message": "conversation deleted successfully",
	})
}

// ClearAllConversations ẩn toàn bộ danh sách cuộc trò chuyện của người dùng hiện tại.
func (h *ConversationHandler) ClearAllConversations(w http.ResponseWriter, r *http.Request) {
	userID, ok := extractUserID(r)
	if !ok {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}

	if err := h.service.ClearAllConversations(r.Context(), userID); err != nil {
		mapConversationError(w, err)
		return
	}

	writeJSON(w, http.StatusOK, map[string]interface{}{
		"success": true,
		"message": "all conversations cleared successfully",
	})
}

