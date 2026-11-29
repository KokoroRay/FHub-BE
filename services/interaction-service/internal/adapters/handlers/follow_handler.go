package handlers

import (
	"net/http"
	"strconv"

	"github.com/fhub/interaction-service/internal/core/ports"
	"github.com/fhub/interaction-service/internal/core/services"
)

// FollowHandler xử lý các HTTP request theo dõi, bỏ theo dõi và thống kê người theo dõi
type FollowHandler struct {
	followService ports.IFollowService
}

// NewFollowHandler khởi tạo FollowHandler
func NewFollowHandler(s ports.IFollowService) *FollowHandler {
	return &FollowHandler{
		followService: s,
	}
}

// FollowUser xử lý POST/PUT /api/interactions/users/{id}/follow để theo dõi người dùng
func (h *FollowHandler) FollowUser(w http.ResponseWriter, r *http.Request) {
	currentUserId, err := extractUserId(r)
	if err != nil {
		respondWithError(w, http.StatusUnauthorized, "Unauthorized")
		return
	}

	targetIdStr := r.PathValue("id")
	targetUserId, err := strconv.ParseInt(targetIdStr, 10, 64)
	if err != nil || targetUserId <= 0 {
		respondWithError(w, http.StatusBadRequest, "Invalid target user ID")
		return
	}

	err = h.followService.FollowUser(r.Context(), currentUserId, targetUserId)
	if err != nil {
		if err == services.ErrCannotFollowSelf {
			respondWithError(w, http.StatusBadRequest, "Cannot follow yourself")
			return
		}
		respondWithError(w, http.StatusInternalServerError, "Failed to follow user")
		return
	}

	respondWithJSON(w, http.StatusOK, map[string]interface{}{
		"success":        true,
		"message":        "Successfully followed user",
		"target_user_id": targetUserId,
		"is_following":   true,
	})
}

// UnfollowUser xử lý DELETE /api/interactions/users/{id}/follow để bỏ theo dõi người dùng
func (h *FollowHandler) UnfollowUser(w http.ResponseWriter, r *http.Request) {
	currentUserId, err := extractUserId(r)
	if err != nil {
		respondWithError(w, http.StatusUnauthorized, "Unauthorized")
		return
	}

	targetIdStr := r.PathValue("id")
	targetUserId, err := strconv.ParseInt(targetIdStr, 10, 64)
	if err != nil || targetUserId <= 0 {
		respondWithError(w, http.StatusBadRequest, "Invalid target user ID")
		return
	}

	err = h.followService.UnfollowUser(r.Context(), currentUserId, targetUserId)
	if err != nil {
		respondWithError(w, http.StatusInternalServerError, "Failed to unfollow user")
		return
	}

	respondWithJSON(w, http.StatusOK, map[string]interface{}{
		"success":        true,
		"message":        "Successfully unfollowed user",
		"target_user_id": targetUserId,
		"is_following":   false,
	})
}

// GetFollowStatus xử lý GET /api/interactions/users/{id}/follow-status để kiểm tra trạng thái theo dõi
func (h *FollowHandler) GetFollowStatus(w http.ResponseWriter, r *http.Request) {
	currentUserId, _ := extractUserId(r)

	targetIdStr := r.PathValue("id")
	targetUserId, err := strconv.ParseInt(targetIdStr, 10, 64)
	if err != nil || targetUserId <= 0 {
		respondWithError(w, http.StatusBadRequest, "Invalid target user ID")
		return
	}

	res, err := h.followService.GetFollowStatus(r.Context(), currentUserId, targetUserId)
	if err != nil {
		respondWithError(w, http.StatusInternalServerError, "Failed to check follow status")
		return
	}

	respondWithJSON(w, http.StatusOK, res)
}

// GetFollowStats xử lý GET /api/interactions/users/{id}/follow-stats để lấy thống kê theo dõi
func (h *FollowHandler) GetFollowStats(w http.ResponseWriter, r *http.Request) {
	currentUserId, _ := extractUserId(r)

	targetIdStr := r.PathValue("id")
	targetUserId, err := strconv.ParseInt(targetIdStr, 10, 64)
	if err != nil || targetUserId <= 0 {
		respondWithError(w, http.StatusBadRequest, "Invalid target user ID")
		return
	}

	stats, err := h.followService.GetFollowStats(r.Context(), currentUserId, targetUserId)
	if err != nil {
		respondWithError(w, http.StatusInternalServerError, "Failed to get follow stats")
		return
	}

	respondWithJSON(w, http.StatusOK, stats)
}

// GetFollowers xử lý GET /api/interactions/users/{id}/followers để lấy danh sách người theo dõi
func (h *FollowHandler) GetFollowers(w http.ResponseWriter, r *http.Request) {
	targetIdStr := r.PathValue("id")
	targetUserId, err := strconv.ParseInt(targetIdStr, 10, 64)
	if err != nil || targetUserId <= 0 {
		respondWithError(w, http.StatusBadRequest, "Invalid target user ID")
		return
	}

	page := 1
	pageSize := 20
	if p := r.URL.Query().Get("page"); p != "" {
		if parsed, err := strconv.Atoi(p); err == nil && parsed > 0 {
			page = parsed
		}
	}
	if ps := r.URL.Query().Get("pageSize"); ps != "" {
		if parsed, err := strconv.Atoi(ps); err == nil && parsed > 0 {
			pageSize = parsed
		}
	}

	res, err := h.followService.GetFollowers(r.Context(), targetUserId, page, pageSize)
	if err != nil {
		respondWithError(w, http.StatusInternalServerError, "Failed to retrieve followers")
		return
	}

	respondWithJSON(w, http.StatusOK, res)
}

// GetFollowing xử lý GET /api/interactions/users/{id}/following để lấy danh sách đang theo dõi
func (h *FollowHandler) GetFollowing(w http.ResponseWriter, r *http.Request) {
	targetIdStr := r.PathValue("id")
	targetUserId, err := strconv.ParseInt(targetIdStr, 10, 64)
	if err != nil || targetUserId <= 0 {
		respondWithError(w, http.StatusBadRequest, "Invalid target user ID")
		return
	}

	page := 1
	pageSize := 20
	if p := r.URL.Query().Get("page"); p != "" {
		if parsed, err := strconv.Atoi(p); err == nil && parsed > 0 {
			page = parsed
		}
	}
	if ps := r.URL.Query().Get("pageSize"); ps != "" {
		if parsed, err := strconv.Atoi(ps); err == nil && parsed > 0 {
			pageSize = parsed
		}
	}

	res, err := h.followService.GetFollowing(r.Context(), targetUserId, page, pageSize)
	if err != nil {
		respondWithError(w, http.StatusInternalServerError, "Failed to retrieve following")
		return
	}

	respondWithJSON(w, http.StatusOK, res)
}
