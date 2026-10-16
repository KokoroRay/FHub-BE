package handlers

import (
	"encoding/json"
	"net/http"
	"strconv"
	"strings"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
)

type ReputationHandler struct {
	reputationService ports.IReputationService
}

func NewReputationHandler(s ports.IReputationService) *ReputationHandler {
	return &ReputationHandler{
		reputationService: s,
	}
}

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

// ProcessEvent handles 19.7 reputation event simulation / manual execution
func (h *ReputationHandler) ProcessEvent(w http.ResponseWriter, r *http.Request) {
	var req domain.ProcessReputationEventRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		respondWithError(w, http.StatusBadRequest, "Invalid request payload")
		return
	}

	// If userId not provided in body, check X-User-Id header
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

// GetAccount handles fetching karma account status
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

// GetHistory handles paginated reputation history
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

// ListRules handles UC29.1: View Reputation Rules List
// Query params: is_active (bool), event_type (string), keyword (string),
// page (int, default 1), page_size (int, default 20, max 100),
// sort_by (rule_id|rule_code|rule_name|event_type|points_delta|created_at|updated_at),
// sort_dir (asc|desc)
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

	// is_active filter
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

	// page
	if pageStr := q.Get("page"); pageStr != "" {
		if v, err := strconv.Atoi(pageStr); err == nil && v > 0 {
			params.Page = v
		} else {
			respondWithError(w, http.StatusBadRequest, "Invalid value for page: must be a positive integer")
			return
		}
	}

	// page_size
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

// GetRuleDetail handles UC29.2: View Rule Detail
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

// CreateRule handles Admin creating a new reputation rule
func (h *ReputationHandler) CreateRule(w http.ResponseWriter, r *http.Request) {
	// Students have read-only access (UC09)
	if role := extractUserRole(r); strings.EqualFold(role, "Student") {
		respondWithError(w, http.StatusForbidden, "Students have read-only access to reputation rules")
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

// UpdateRule handles Admin updating an existing reputation rule
func (h *ReputationHandler) UpdateRule(w http.ResponseWriter, r *http.Request) {
	// Students have read-only access (UC09)
	if role := extractUserRole(r); strings.EqualFold(role, "Student") {
		respondWithError(w, http.StatusForbidden, "Students have read-only access to reputation rules")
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
