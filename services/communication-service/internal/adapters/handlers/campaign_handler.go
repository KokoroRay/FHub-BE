package handlers

import (
	"encoding/json"
	"net/http"
	"strconv"

	"github.com/fhub/communication-service/internal/core/ports"
)

type CampaignHandler struct {
	service ports.ICampaignService
}

func NewCampaignHandler(service ports.ICampaignService) *CampaignHandler {
	return &CampaignHandler{service: service}
}

func (h *CampaignHandler) CreateBroadcast(w http.ResponseWriter, r *http.Request) {
	// In a real app, userId should be extracted from JWT claims in context
	userId := int64(1) // hardcoded for now or extract from headers

	var req ports.CreateBroadcastReq
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		http.Error(w, err.Error(), http.StatusBadRequest)
		return
	}

	campaign, err := h.service.CreateOfficialBroadcast(r.Context(), req, userId)
	if err != nil {
		http.Error(w, err.Error(), http.StatusInternalServerError)
		return
	}

	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(http.StatusCreated)
	json.NewEncoder(w).Encode(campaign)
}

func (h *CampaignHandler) DeleteBroadcast(w http.ResponseWriter, r *http.Request) {
	userId := int64(1)

	idStr := r.PathValue("id")
	id, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil {
		http.Error(w, "invalid id", http.StatusBadRequest)
		return
	}

	if err := h.service.DeleteOfficialBroadcast(r.Context(), id, userId); err != nil {
		http.Error(w, err.Error(), http.StatusInternalServerError)
		return
	}

	w.WriteHeader(http.StatusOK)
}
