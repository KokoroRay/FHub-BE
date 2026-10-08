package handlers

import (
	"net/http"

	"github.com/fhub/interaction-service/internal/core/ports"
)

type VoteHandler struct {
	voteService ports.IVoteService
}

func NewVoteHandler(s ports.IVoteService) *VoteHandler {
	return &VoteHandler{
		voteService: s,
	}
}

func (h *VoteHandler) GetMyVotes(w http.ResponseWriter, r *http.Request) {
	userId, err := extractUserId(r)
	if err != nil {
		respondWithError(w, http.StatusUnauthorized, "Unauthorized")
		return
	}

	votes, err := h.voteService.GetUserVoteHistory(r.Context(), userId)
	if err != nil {
		handleReputationDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, votes)
}
