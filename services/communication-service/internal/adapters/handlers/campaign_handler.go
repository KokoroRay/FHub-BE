package handlers

import (
	"encoding/json"
	"errors"
	"net/http"
	"strconv"
	"strings"

	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/internal/core/services"
	"github.com/fhub/communication-service/pkg/auth"
)

// CampaignHandler xử lý các HTTP request liên quan đến Official Broadcast
// dành cho School Representative.
type CampaignHandler struct {
	service ports.ICampaignService
}

// NewCampaignHandler khởi tạo handler với dependency injection.
func NewCampaignHandler(service ports.ICampaignService) *CampaignHandler {
	return &CampaignHandler{service: service}
}

// ─── Helpers ──────────────────────────────────────────────────────────────────

// extractActorID trích xuất ID của actor từ Bearer token hoặc X-User-Id header.
func extractActorID(r *http.Request) (int64, bool) {
	id, err := auth.ExtractUserIdFromRequest(r)
	if err != nil || id <= 0 {
		return 0, false
	}
	return id, true
}

// extractActorType đọc X-Actor-Type header.
// Trả về "staff" nếu header = "staff", mặc định "user".
func extractActorType(r *http.Request) string {
	t := strings.ToLower(strings.TrimSpace(r.Header.Get("X-Actor-Type")))
	if t == "staff" {
		return "staff"
	}
	return "user"
}

// mapBroadcastError dịch sentinel error thành HTTP status code chuẩn hoá.
func mapBroadcastError(w http.ResponseWriter, err error) {
	switch {
	case errors.Is(err, services.ErrBroadcastNotFound):
		writeError(w, http.StatusNotFound, "broadcast not found")
	case errors.Is(err, services.ErrBroadcastAlreadyDeleted):
		writeError(w, http.StatusConflict, "broadcast has already been deleted")
	case errors.Is(err, services.ErrBroadcastValidation):
		// Giữ nguyên message từ service để client biết field nào sai
		writeError(w, http.StatusBadRequest, err.Error())
	case errors.Is(err, services.ErrActorAccountNotFound):
		writeError(w, http.StatusNotFound, "communication account not found; please ensure your account is registered")
	case errors.Is(err, services.ErrInvalidStatusTransition):
		writeError(w, http.StatusBadRequest, "invalid status: only DRAFT and PUBLISHED are allowed via update")
	default:
		writeError(w, http.StatusInternalServerError, "internal server error")
	}
}

// ─── POST /api/communication/broadcasts ───────────────────────────────────────

// CreateBroadcast tạo Official Broadcast mới với audience filter.
// Header bắt buộc: X-User-Id (StaffId của Rep), X-Actor-Type: staff
func (h *CampaignHandler) CreateBroadcast(w http.ResponseWriter, r *http.Request) {
	actorID, ok := extractActorID(r)
	if !ok {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}
	actorType := extractActorType(r)

	var req ports.CreateBroadcastReq
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		writeError(w, http.StatusBadRequest, "invalid request body: "+err.Error())
		return
	}

	campaign, err := h.service.CreateOfficialBroadcast(r.Context(), req, actorID, actorType)
	if err != nil {
		mapBroadcastError(w, err)
		return
	}

	writeJSON(w, http.StatusCreated, campaign)
}

// ─── GET /api/communication/broadcasts ────────────────────────────────────────

// ListBroadcasts trả về danh sách broadcast của Rep (phân trang, lọc).
// Query params: status (string), search (string), page (int), page_size (int)
func (h *CampaignHandler) ListBroadcasts(w http.ResponseWriter, r *http.Request) {
	actorID, ok := extractActorID(r)
	if !ok {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}
	actorType := extractActorType(r)

	q := r.URL.Query()
	filter := ports.BroadcastFilter{
		Status:     strings.ToUpper(strings.TrimSpace(q.Get("status"))),
		Search:     strings.TrimSpace(q.Get("search")),
		PageNumber: 1,
		PageSize:   20,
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

	result, err := h.service.ListBroadcasts(r.Context(), actorID, actorType, filter)
	if err != nil {
		mapBroadcastError(w, err)
		return
	}

	writeJSON(w, http.StatusOK, result)
}

// ─── GET /api/communication/broadcasts/{id} ───────────────────────────────────

// GetBroadcastDetail lấy chi tiết một broadcast theo ID (chỉ chủ sở hữu).
func (h *CampaignHandler) GetBroadcastDetail(w http.ResponseWriter, r *http.Request) {
	actorID, ok := extractActorID(r)
	if !ok {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}
	actorType := extractActorType(r)

	idStr := r.PathValue("id")
	id, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil || id <= 0 {
		writeError(w, http.StatusBadRequest, "invalid broadcast id")
		return
	}

	campaign, err := h.service.GetBroadcastDetail(r.Context(), id, actorID, actorType)
	if err != nil {
		mapBroadcastError(w, err)
		return
	}

	writeJSON(w, http.StatusOK, campaign)
}

// ─── PUT /api/communication/broadcasts/{id} ───────────────────────────────────

// UpdateBroadcast cập nhật nội dung / metadata của một broadcast (partial update).
func (h *CampaignHandler) UpdateBroadcast(w http.ResponseWriter, r *http.Request) {
	actorID, ok := extractActorID(r)
	if !ok {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}
	actorType := extractActorType(r)

	idStr := r.PathValue("id")
	id, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil || id <= 0 {
		writeError(w, http.StatusBadRequest, "invalid broadcast id")
		return
	}

	var req ports.UpdateBroadcastReq
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		writeError(w, http.StatusBadRequest, "invalid request body: "+err.Error())
		return
	}

	campaign, err := h.service.UpdateBroadcast(r.Context(), id, actorID, actorType, req)
	if err != nil {
		mapBroadcastError(w, err)
		return
	}

	writeJSON(w, http.StatusOK, campaign)
}

// ─── DELETE /api/communication/broadcasts/{id} ────────────────────────────────

// DeleteBroadcast xoá mềm một broadcast (Status = DELETED).
func (h *CampaignHandler) DeleteBroadcast(w http.ResponseWriter, r *http.Request) {
	actorID, ok := extractActorID(r)
	if !ok {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}
	actorType := extractActorType(r)

	idStr := r.PathValue("id")
	id, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil || id <= 0 {
		writeError(w, http.StatusBadRequest, "invalid broadcast id")
		return
	}

	if err := h.service.DeleteOfficialBroadcast(r.Context(), id, actorID, actorType); err != nil {
		mapBroadcastError(w, err)
		return
	}

	writeJSON(w, http.StatusOK, map[string]string{"message": "broadcast deleted successfully"})
}
