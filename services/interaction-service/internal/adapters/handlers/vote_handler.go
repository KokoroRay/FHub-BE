package handlers

import (
	"encoding/json"
	"errors"
	"net/http"
	"strconv"
	"strings"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
)

type VoteHandler struct {
	voteService ports.IVoteService
}

func NewVoteHandler(s ports.IVoteService) *VoteHandler {
	return &VoteHandler{voteService: s}
}

// handleVoteDomainError maps vote domain errors to HTTP status codes.
func handleVoteDomainError(w http.ResponseWriter, err error) {
	switch {
	case errors.Is(err, domain.ErrInvalidInput):
		respondWithError(w, http.StatusBadRequest, err.Error())
	case errors.Is(err, domain.ErrNotFound):
		respondWithError(w, http.StatusNotFound, err.Error())
	case errors.Is(err, domain.ErrUnauthorized):
		respondWithError(w, http.StatusUnauthorized, err.Error())
	case errors.Is(err, domain.ErrForbidden):
		respondWithError(w, http.StatusForbidden, err.Error())
	case errors.Is(err, domain.ErrAccountDeactivated):
		respondWithError(w, http.StatusForbidden, err.Error())
	default:
		respondWithError(w, http.StatusInternalServerError, domain.ErrInternal.Error())
	}
}

// GetMyVotes handles GET /api/interactions/me/votes
func (h *VoteHandler) GetMyVotes(w http.ResponseWriter, r *http.Request) {
	userId, err := extractUserId(r)
	if err != nil {
		respondWithError(w, http.StatusUnauthorized, "Unauthorized: missing or invalid X-User-Id header")
		return
	}

	votes, err := h.voteService.GetUserVoteHistory(r.Context(), userId)
	if err != nil {
		handleVoteDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, votes)
}

// ProcessVote handles PUT /api/votes
// Body: { "target_type": "ARTICLE", "target_id": 42, "vote_value": 1 }
// Responds 200 with the updated VoteResponse.
// If toggled off (same value as existing), vote is revoked and RevokedAt is set.
func (h *VoteHandler) ProcessVote(w http.ResponseWriter, r *http.Request) {
	userId, err := extractUserId(r)
	if err != nil {
		respondWithError(w, http.StatusUnauthorized, "Unauthorized: missing or invalid X-User-Id header")
		return
	}

	if r.Body == nil {
		respondWithError(w, http.StatusBadRequest, "Request body is required")
		return
	}

	var req domain.ProcessVoteRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		respondWithError(w, http.StatusBadRequest, "Invalid JSON payload")
		return
	}

	result, err := h.voteService.ProcessVote(r.Context(), userId, req)
	if err != nil {
		handleVoteDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, result)
}

// RemoveVote handles DELETE /api/votes/{targetType}/{targetId}
// Soft-deletes (revokes) the caller's active vote on the given target.
func (h *VoteHandler) RemoveVote(w http.ResponseWriter, r *http.Request) {
	userId, err := extractUserId(r)
	if err != nil {
		respondWithError(w, http.StatusUnauthorized, "Unauthorized: missing or invalid X-User-Id header")
		return
	}

	targetType := r.PathValue("targetType")
	targetIdStr := r.PathValue("targetId")

	if strings.TrimSpace(targetType) == "" {
		respondWithError(w, http.StatusBadRequest, "targetType path parameter is required")
		return
	}

	targetId, err := strconv.ParseInt(targetIdStr, 10, 64)
	if err != nil || targetId <= 0 {
		respondWithError(w, http.StatusBadRequest, "targetId must be a positive integer")
		return
	}

	if err := h.voteService.RemoveVote(r.Context(), userId, targetType, targetId); err != nil {
		handleVoteDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, map[string]string{"message": "Vote removed successfully"})
}

// GetVoteStats handles GET /api/votes/stats/{targetType}/{targetId}
// Returns aggregated upvote/downvote counts and the caller's own vote value.
func (h *VoteHandler) GetVoteStats(w http.ResponseWriter, r *http.Request) {
	userId, err := extractUserId(r)
	if err != nil {
		respondWithError(w, http.StatusUnauthorized, "Unauthorized: missing or invalid X-User-Id header")
		return
	}

	targetType := r.PathValue("targetType")
	targetIdStr := r.PathValue("targetId")

	if strings.TrimSpace(targetType) == "" {
		respondWithError(w, http.StatusBadRequest, "targetType path parameter is required")
		return
	}

	targetId, err := strconv.ParseInt(targetIdStr, 10, 64)
	if err != nil || targetId <= 0 {
		respondWithError(w, http.StatusBadRequest, "targetId must be a positive integer")
		return
	}

	stats, err := h.voteService.GetVoteStats(r.Context(), userId, targetType, targetId)
	if err != nil {
		handleVoteDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, stats)
}
