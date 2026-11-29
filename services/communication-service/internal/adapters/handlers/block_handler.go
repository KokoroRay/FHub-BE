package handlers

import (
	"encoding/json"
	"errors"
	"net/http"
	"strconv"
	"unicode/utf8"

	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/internal/core/services"
)

// BlockHandler xử lý các HTTP request liên quan đến Chặn / Bỏ chặn người dùng.
type BlockHandler struct {
	service ports.IBlockService
}

// NewBlockHandler khởi tạo BlockHandler.
func NewBlockHandler(svc ports.IBlockService) *BlockHandler {
	return &BlockHandler{service: svc}
}

// mapBlockError chuyển đổi lỗi nghiệp vụ chặn người dùng thành mã trạng thái HTTP tương ứng.
func mapBlockError(w http.ResponseWriter, err error) {
	switch {
	case errors.Is(err, services.ErrCannotBlockSelf):
		writeError(w, http.StatusBadRequest, "cannot block yourself")
	case errors.Is(err, services.ErrAlreadyBlocked):
		writeError(w, http.StatusConflict, "user is already blocked")
	case errors.Is(err, services.ErrTargetNotFound):
		writeError(w, http.StatusNotFound, "target user or account not found")
	case errors.Is(err, services.ErrBlockNotFound):
		writeError(w, http.StatusNotFound, "block record not found")
	case errors.Is(err, services.ErrAccountNotFound):
		writeError(w, http.StatusNotFound, "communication account not found")
	default:
		writeError(w, http.StatusInternalServerError, "internal server error")
	}
}

// ─────────────────────────────────────────────────────────────────────────────
// GET /api/communication/blocks
// Query params: page (int), page_size (int)
// ─────────────────────────────────────────────────────────────────────────────

// ListBlockedUsers trả về danh sách phân trang người dùng đang bị chặn bởi người dùng hiện tại.
func (h *BlockHandler) ListBlockedUsers(w http.ResponseWriter, r *http.Request) {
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

	result, err := h.service.ListBlockedUsers(r.Context(), userID, page, pageSize)
	if err != nil {
		mapBlockError(w, err)
		return
	}

	writeJSON(w, http.StatusOK, result)
}

// ─────────────────────────────────────────────────────────────────────────────
// POST /api/communication/blocks
// Body: { "target_account_id"?: int, "target_user_id"?: int, "reason"?: string }
// ─────────────────────────────────────────────────────────────────────────────

// BlockUser xử lý yêu cầu chặn một tài khoản/người dùng khác.
func (h *BlockHandler) BlockUser(w http.ResponseWriter, r *http.Request) {
	userID, ok := extractUserID(r)
	if !ok {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}

	var req ports.BlockUserRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		writeError(w, http.StatusBadRequest, "invalid JSON payload")
		return
	}

	if (req.TargetAccountId == nil || *req.TargetAccountId <= 0) &&
		(req.TargetUserId == nil || *req.TargetUserId <= 0) {
		writeError(w, http.StatusBadRequest, "target_account_id or target_user_id is required")
		return
	}

	if req.Reason != nil && utf8.RuneCountInString(*req.Reason) > 500 {
		writeError(w, http.StatusBadRequest, "reason cannot exceed 500 characters")
		return
	}

	block, err := h.service.BlockUser(r.Context(), userID, req)
	if err != nil {
		mapBlockError(w, err)
		return
	}

	writeJSON(w, http.StatusCreated, map[string]interface{}{
		"message": "User has been blocked successfully.",
		"block":   block,
	})
}

// ─────────────────────────────────────────────────────────────────────────────
// DELETE /api/communication/blocks/{id}
// ─────────────────────────────────────────────────────────────────────────────

// UnblockUser xử lý yêu cầu bỏ chặn người dùng theo block ID hoặc account ID.
func (h *BlockHandler) UnblockUser(w http.ResponseWriter, r *http.Request) {
	userID, ok := extractUserID(r)
	if !ok {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}

	idStr := r.PathValue("id")
	targetID, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil || targetID <= 0 {
		writeError(w, http.StatusBadRequest, "invalid block or target id")
		return
	}

	if err := h.service.UnblockUser(r.Context(), userID, targetID); err != nil {
		mapBlockError(w, err)
		return
	}

	writeJSON(w, http.StatusOK, map[string]string{
		"message": "User has been unblocked successfully.",
	})
}
