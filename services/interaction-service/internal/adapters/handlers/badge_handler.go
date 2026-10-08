package handlers

import (
	"encoding/json"
	"net/http"
	"strconv"
	"strings"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
)

type BadgeHandler struct {
	badgeService ports.IBadgeService
}

func NewBadgeHandler(s ports.IBadgeService) *BadgeHandler {
	return &BadgeHandler{
		badgeService: s,
	}
}

// EvaluateBadges handles 19.8 automated or manual trigger of badge evaluation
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

// GetUserBadges handles listing all earned active badges for a given user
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

// AwardManual handles Admin manually awarding a badge to a user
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

// RevokeBadge handles Admin revoking an awarded badge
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

// CreateBadge handles Admin defining a new achievement badge
func (h *BadgeHandler) CreateBadge(w http.ResponseWriter, r *http.Request) {
	var req domain.CreateBadgeRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		respondWithError(w, http.StatusBadRequest, "Invalid request payload")
		return
	}

	badge, err := h.badgeService.CreateBadge(r.Context(), req)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusCreated, badge)
}

// ListBadges handles retrieving achievement badges with optional is_active filter
func (h *BadgeHandler) ListBadges(w http.ResponseWriter, r *http.Request) {
	var isActive *bool
	if activeStr := r.URL.Query().Get("is_active"); activeStr != "" {
		if b, err := strconv.ParseBool(activeStr); err == nil {
			isActive = &b
		}
	}

	badges, err := h.badgeService.ListBadges(r.Context(), isActive)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, badges)
}

// GetBadgeDetail handles viewing details of a specific badge rule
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

// UpdateBadge handles Admin updating an existing achievement badge rule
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

	badge, err := h.badgeService.UpdateBadge(r.Context(), badgeId, req)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, badge)
}

// DeleteBadge handles Admin deleting an existing achievement badge rule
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

// GetMyBadges handles listing all earned badges for the authenticated user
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
