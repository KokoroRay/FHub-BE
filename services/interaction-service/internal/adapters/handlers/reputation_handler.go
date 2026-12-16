package handlers

import (
	"encoding/json"
	"net/http"
	"strconv"
	"strings"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"github.com/fhub/interaction-service/pkg/auth"
)

/*
LUỒNG DỮ LIỆU REPUTATION HANDLER (TỪ TRÊN XUỐNG DƯỚI):
1. Nhận HTTP request từ Client/Ingress (`/api/reputation...`, `/api/admin/reputation/rules...`, `/api/interactions/rules...`).
2. Parse tham số query/path/JSON body và kiểm tra quyền/UserID từ context/header.
3. Chuyển tiếp xuống `ports.IReputationService` (`reputation_service.go`) để xử lý quy tắc Karma & giao dịch điểm.
4. Nhận kết quả (hoặc map lỗi qua `handleReputationDomainError`) và trả JSON response về lại Client.
*/

// ReputationHandler xử lý các HTTP request liên quan đến điểm Karma và quy tắc tính điểm uy tín
type ReputationHandler struct {
	reputationService ports.IReputationService
}

// NewReputationHandler khởi tạo ReputationHandler
func NewReputationHandler(s ports.IReputationService) *ReputationHandler {
	return &ReputationHandler{
		reputationService: s,
	}
}

// handleReputationDomainError ánh xạ lỗi nghiệp vụ Karma và Badge sang mã trạng thái HTTP
func handleReputationDomainError(w http.ResponseWriter, err error) {
	switch err {
	case domain.ErrNotFound, domain.ErrRuleNotFound, domain.ErrBadgeNotFound:
		respondWithError(w, http.StatusNotFound, err.Error())
	case domain.ErrRuleInactive, domain.ErrBadgeInactive, domain.ErrInvalidInput:
		respondWithError(w, http.StatusBadRequest, err.Error())
	case domain.ErrAccountDeactivated, domain.ErrForbidden:
		respondWithError(w, http.StatusForbidden, err.Error())
	case domain.ErrDailyLimitExceeded:
		respondWithError(w, http.StatusTooManyRequests, err.Error())
	case domain.ErrDuplicateEvent, domain.ErrBadgeAlreadyAwarded, domain.ErrRuleAlreadyExists, domain.ErrBadgeAlreadyExists, domain.ErrBadgeInUse:
		respondWithError(w, http.StatusConflict, err.Error())
	case domain.ErrUnauthorized:
		respondWithError(w, http.StatusUnauthorized, err.Error())
	default:
		respondWithError(w, http.StatusInternalServerError, err.Error())
	}
}

// ProcessEvent xử lý sự kiện cộng/trừ điểm Karma theo yêu cầu trực tiếp hoặc mô phỏng
func (h *ReputationHandler) ProcessEvent(w http.ResponseWriter, r *http.Request) {
	var req domain.ProcessReputationEventRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		respondWithError(w, http.StatusBadRequest, "Invalid request payload")
		return
	}

	// Nếu body không truyền userId thì lấy từ token/header xác thực
	if req.UserId <= 0 {
		if uid, err := extractUserId(r); err == nil && uid > 0 {
			req.UserId = uid
		}
	}

	resp, err := h.reputationService.ProcessEvent(r.Context(), req)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, resp)
}

// GetAccount xử lý lấy thông tin tài khoản tương tác và điểm Karma hiện tại
func (h *ReputationHandler) GetAccount(w http.ResponseWriter, r *http.Request) {
	idStr := r.PathValue("userId")
	if idStr == "" {
		parts := strings.Split(r.URL.Path, "/")
		if len(parts) >= 5 {
			idStr = parts[4]
		}
	}
	userId, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil || userId <= 0 {
		respondWithError(w, http.StatusBadRequest, "Invalid user ID format")
		return
	}

	resp, err := h.reputationService.GetAccountByUserId(r.Context(), userId)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, resp)
}

// GetHistory xử lý lấy lịch sử giao dịch Karma có phân trang
func (h *ReputationHandler) GetHistory(w http.ResponseWriter, r *http.Request) {
	idStr := r.PathValue("userId")
	if idStr == "" {
		parts := strings.Split(r.URL.Path, "/")
		if len(parts) >= 5 {
			idStr = parts[4]
		}
	}
	userId, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil || userId <= 0 {
		respondWithError(w, http.StatusBadRequest, "Invalid user ID format")
		return
	}

	limit := 20
	if l := r.URL.Query().Get("limit"); l != "" {
		if parsed, err := strconv.Atoi(l); err == nil && parsed > 0 {
			limit = parsed
		}
	}
	offset := 0
	if o := r.URL.Query().Get("offset"); o != "" {
		if parsed, err := strconv.Atoi(o); err == nil && parsed >= 0 {
			offset = parsed
		}
	}

	resp, err := h.reputationService.GetHistory(r.Context(), userId, limit, offset)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, resp)
}

// ListRules xử lý lấy danh sách quy tắc Karma hỗ trợ lọc (is_active, event_type, keyword), phân trang và sắp xếp
func (h *ReputationHandler) ListRules(w http.ResponseWriter, r *http.Request) {
	q := r.URL.Query()

	keyword := strings.TrimSpace(q.Get("keyword"))
	if keyword == "" {
		keyword = strings.TrimSpace(q.Get("search"))
	}

	params := domain.ReputationRulesListParams{
		EventType: strings.TrimSpace(q.Get("event_type")),
		Keyword:   keyword,
		SortBy:    strings.TrimSpace(q.Get("sort_by")),
		SortDir:   strings.TrimSpace(q.Get("sort_dir")),
	}

	// Lọc theo trạng thái hoạt động
	if activeStr := q.Get("is_active"); activeStr != "" {
		if strings.EqualFold(activeStr, "all") {
			params.IsActive = nil
		} else if b, err := strconv.ParseBool(activeStr); err == nil {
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

	result, err := h.reputationService.ListRules(r.Context(), params)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}
	respondWithJSON(w, http.StatusOK, result)
}

// GetRuleDetail xử lý xem thông tin chi tiết một quy tắc Karma theo ID
func (h *ReputationHandler) GetRuleDetail(w http.ResponseWriter, r *http.Request) {
	idStr := r.PathValue("id")
	if idStr == "" {
		parts := strings.Split(r.URL.Path, "/")
		idStr = parts[len(parts)-1]
	}

	ruleId, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil || ruleId <= 0 {
		respondWithError(w, http.StatusBadRequest, "Invalid rule ID format")
		return
	}

	rule, err := h.reputationService.GetRuleById(r.Context(), ruleId)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, rule)
}

// CreateRule xử lý tạo mới quy tắc Karma từ quản trị viên
func (h *ReputationHandler) CreateRule(w http.ResponseWriter, r *http.Request) {
	// Chỉ người quản trị đủ quyền (Admin/Staff) mới được tạo quy tắc uy tín
	isAdmin, err := auth.IsAdminOrStaffFromRequest(r)
	if err != nil {
		respondWithError(w, http.StatusUnauthorized, "Unauthorized: admin authentication required")
		return
	}
	if !isAdmin {
		respondWithError(w, http.StatusForbidden, "Forbidden: only authorized administrators can manage reputation rules")
		return
	}

	var req domain.CreateReputationRuleRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		respondWithError(w, http.StatusBadRequest, "Invalid request payload")
		return
	}

	if req.CreatedByStaffId == nil {
		if staffId, err := extractUserId(r); err == nil && staffId > 0 {
			req.CreatedByStaffId = &staffId
		}
	}

	rule, err := h.reputationService.CreateRule(r.Context(), req)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusCreated, rule)
}

// UpdateRule xử lý cập nhật quy tắc Karma từ quản trị viên
func (h *ReputationHandler) UpdateRule(w http.ResponseWriter, r *http.Request) {
	// Chỉ người quản trị đủ quyền (Admin/Staff) mới được cập nhật quy tắc uy tín
	isAdmin, err := auth.IsAdminOrStaffFromRequest(r)
	if err != nil {
		respondWithError(w, http.StatusUnauthorized, "Unauthorized: admin authentication required")
		return
	}
	if !isAdmin {
		respondWithError(w, http.StatusForbidden, "Forbidden: only authorized administrators can manage reputation rules")
		return
	}

	idStr := r.PathValue("id")
	if idStr == "" {
		parts := strings.Split(r.URL.Path, "/")
		idStr = parts[len(parts)-1]
	}

	ruleId, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil || ruleId <= 0 {
		respondWithError(w, http.StatusBadRequest, "Invalid rule ID format")
		return
	}

	var req domain.UpdateReputationRuleRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		respondWithError(w, http.StatusBadRequest, "Invalid request payload")
		return
	}

	if req.UpdatedByStaffId == nil {
		if staffId, err := extractUserId(r); err == nil && staffId > 0 {
			req.UpdatedByStaffId = &staffId
		}
	}

	rule, err := h.reputationService.UpdateRule(r.Context(), ruleId, req)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, rule)
}
