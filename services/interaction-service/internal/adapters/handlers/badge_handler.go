package handlers

import (
	"encoding/json"
	"net/http"
	"strconv"
	"strings"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
)

/*
LUỒNG DỮ LIỆU BADGE HANDLER (TỪ TRÊN XUỐNG DƯỚI):
1. Nhận HTTP request từ Client/Ingress (`/api/badges...`, `/api/admin/badges...`, `/api/interactions/me/badges...`).
2. Trích xuất `userID` / `badgeID` từ URL path hoặc JWT/header và decode JSON payload.
3. Chuyển tiếp xuống `ports.IBadgeService` (`badge_service.go`) để quản lý rule huy hiệu hoặc đánh giá/trao huy hiệu.
4. Nhận kết quả (hoặc lỗi từ `domain/errors.go`) và trả JSON response về lại Client.
*/

// BadgeHandler xử lý các HTTP request liên quan đến quản lý và trao Badge
type BadgeHandler struct {
	badgeService ports.IBadgeService
}

// NewBadgeHandler khởi tạo BadgeHandler
func NewBadgeHandler(s ports.IBadgeService) *BadgeHandler {
	return &BadgeHandler{
		badgeService: s,
	}
}

// EvaluateBadges xử lý kích hoạt đánh giá và trao Badge tự động cho một người dùng
func (h *BadgeHandler) EvaluateBadges(w http.ResponseWriter, r *http.Request) {
	parts := strings.Split(r.URL.Path, "/")
	// /api/badges/evaluate/{userId} -> ["", "api", "badges", "evaluate", "123"]
	if len(parts) < 5 {
		respondWithError(w, http.StatusBadRequest, "Missing user ID in URL path")
		return
	}
	userId, err := strconv.ParseInt(parts[4], 10, 64)
	if err != nil || userId <= 0 {
		respondWithError(w, http.StatusBadRequest, "Invalid user ID format")
		return
	}

	result, err := h.badgeService.EvaluateAndAward(r.Context(), userId)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, result)
}

// GetUserBadges xử lý lấy danh sách Badge đang hiệu lực của một người dùng theo userId
func (h *BadgeHandler) GetUserBadges(w http.ResponseWriter, r *http.Request) {
	parts := strings.Split(r.URL.Path, "/")
	// /api/users/{userId}/badges -> ["", "api", "users", "123", "badges"]
	if len(parts) < 5 {
		respondWithError(w, http.StatusBadRequest, "Missing user ID in URL path")
		return
	}
	userId, err := strconv.ParseInt(parts[3], 10, 64)
	if err != nil || userId <= 0 {
		respondWithError(w, http.StatusBadRequest, "Invalid user ID format")
		return
	}

	badges, err := h.badgeService.GetUserBadges(r.Context(), userId)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, badges)
}

// AwardManual xử lý yêu cầu trao Badge thủ công từ quản trị viên
func (h *BadgeHandler) AwardManual(w http.ResponseWriter, r *http.Request) {
	adminId, _ := extractUserId(r)

	var req domain.AwardBadgeRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		respondWithError(w, http.StatusBadRequest, "Invalid request payload")
		return
	}

	resp, err := h.badgeService.AwardManual(r.Context(), adminId, req)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusCreated, resp)
}

// RevokeBadge xử lý yêu cầu thu hồi Badge đã trao từ quản trị viên
func (h *BadgeHandler) RevokeBadge(w http.ResponseWriter, r *http.Request) {
	adminId, _ := extractUserId(r)

	parts := strings.Split(r.URL.Path, "/")
	// /api/admin/badges/revoke/{userBadgeId} -> ["", "api", "admin", "badges", "revoke", "123"]
	if len(parts) < 6 {
		respondWithError(w, http.StatusBadRequest, "Missing user badge ID in URL path")
		return
	}
	userBadgeId, err := strconv.ParseInt(parts[5], 10, 64)
	if err != nil || userBadgeId <= 0 {
		respondWithError(w, http.StatusBadRequest, "Invalid user badge ID format")
		return
	}

	var req domain.RevokeBadgeRequest
	_ = json.NewDecoder(r.Body).Decode(&req)
	req.UserBadgeId = userBadgeId

	err = h.badgeService.RevokeBadge(r.Context(), adminId, req)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, map[string]string{
		"message": "User badge successfully revoked",
	})
}

// CreateBadge xử lý tạo mới định nghĩa Badge từ quản trị viên
func (h *BadgeHandler) CreateBadge(w http.ResponseWriter, r *http.Request) {
	var req domain.CreateBadgeRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		respondWithError(w, http.StatusBadRequest, "Invalid request payload")
		return
	}

	if req.CreatedByStaffId == nil {
		if staffId, err := extractUserId(r); err == nil && staffId > 0 {
			req.CreatedByStaffId = &staffId
		}
	}

	badge, err := h.badgeService.CreateBadge(r.Context(), req)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusCreated, badge)
}

// ListBadges xử lý truy vấn danh sách Badge hỗ trợ lọc (is_active, criteria_type, keyword), phân trang và sắp xếp
func (h *BadgeHandler) ListBadges(w http.ResponseWriter, r *http.Request) {
	q := r.URL.Query()

	params := domain.BadgeListParams{
		CriteriaType: strings.TrimSpace(q.Get("criteria_type")),
		Keyword:      strings.TrimSpace(q.Get("keyword")),
		SortBy:       strings.TrimSpace(q.Get("sort_by")),
		SortDir:      strings.TrimSpace(q.Get("sort_dir")),
	}

	// Lọc theo trạng thái hoạt động
	if activeStr := q.Get("is_active"); activeStr != "" {
		if b, err := strconv.ParseBool(activeStr); err == nil {
			params.IsActive = &b
		} else {
			respondWithError(w, http.StatusBadRequest, "Invalid value for is_active: must be true or false")
			return
		}
	}

	// Tham số số trang
	if pageStr := q.Get("page"); pageStr != "" {
		if v, err := strconv.Atoi(pageStr); err == nil && v > 0 {
			params.Page = v
		} else {
			respondWithError(w, http.StatusBadRequest, "Invalid value for page: must be a positive integer")
			return
		}
	}

	// Tham số kích thước trang
	if sizeStr := q.Get("page_size"); sizeStr != "" {
		if v, err := strconv.Atoi(sizeStr); err == nil && v > 0 {
			params.PageSize = v
		} else {
			respondWithError(w, http.StatusBadRequest, "Invalid value for page_size: must be a positive integer")
			return
		}
	}

	result, err := h.badgeService.ListBadges(r.Context(), params)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, result)
}

// GetBadgeDetail xử lý xem thông tin chi tiết một định nghĩa Badge theo ID
func (h *BadgeHandler) GetBadgeDetail(w http.ResponseWriter, r *http.Request) {
	idStr := r.PathValue("id")
	if idStr == "" {
		parts := strings.Split(r.URL.Path, "/")
		idStr = parts[len(parts)-1]
	}
	badgeId, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil || badgeId <= 0 {
		respondWithError(w, http.StatusBadRequest, "Invalid badge ID format")
		return
	}

	badge, err := h.badgeService.GetBadgeById(r.Context(), badgeId)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, badge)
}

// UpdateBadge xử lý cập nhật định nghĩa Badge từ quản trị viên
func (h *BadgeHandler) UpdateBadge(w http.ResponseWriter, r *http.Request) {
	idStr := r.PathValue("id")
	if idStr == "" {
		parts := strings.Split(r.URL.Path, "/")
		idStr = parts[len(parts)-1]
	}
	badgeId, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil || badgeId <= 0 {
		respondWithError(w, http.StatusBadRequest, "Invalid badge ID format")
		return
	}

	var req domain.UpdateBadgeRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		respondWithError(w, http.StatusBadRequest, "Invalid request payload")
		return
	}

	if req.UpdatedByStaffId == nil {
		if staffId, err := extractUserId(r); err == nil && staffId > 0 {
			req.UpdatedByStaffId = &staffId
		}
	}

	badge, err := h.badgeService.UpdateBadge(r.Context(), badgeId, req)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, badge)
}

// DeleteBadge xử lý xóa định nghĩa Badge từ quản trị viên
func (h *BadgeHandler) DeleteBadge(w http.ResponseWriter, r *http.Request) {
	idStr := r.PathValue("id")
	if idStr == "" {
		parts := strings.Split(r.URL.Path, "/")
		idStr = parts[len(parts)-1]
	}
	badgeId, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil || badgeId <= 0 {
		respondWithError(w, http.StatusBadRequest, "Invalid badge ID format")
		return
	}

	err = h.badgeService.DeleteBadge(r.Context(), badgeId)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, map[string]string{
		"message": "Badge rule deleted successfully",
	})
}

// GetMyBadges xử lý lấy danh sách Badge đã đạt được của người dùng hiện tại
func (h *BadgeHandler) GetMyBadges(w http.ResponseWriter, r *http.Request) {
	userId, err := extractUserId(r)
	if err != nil {
		respondWithError(w, http.StatusUnauthorized, "Unauthorized")
		return
	}

	badges, err := h.badgeService.GetUserBadges(r.Context(), userId)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, badges)
}
