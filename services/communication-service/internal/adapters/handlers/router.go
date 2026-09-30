package handlers

import (
	"encoding/json"
	"net/http"
)

func SetupRouter(campaignHandler *CampaignHandler) *http.ServeMux {
	mux := http.NewServeMux()

	mux.HandleFunc("GET /health", func(w http.ResponseWriter, r *http.Request) {
		w.Header().Set("Content-Type", "application/json")
		w.WriteHeader(http.StatusOK)
		json.NewEncoder(w).Encode(map[string]string{
			"status":  "healthy",
			"service": "communication-service",
		})
	})

	if campaignHandler != nil {
		mux.HandleFunc("POST /api/communication/broadcasts", campaignHandler.CreateBroadcast)
		mux.HandleFunc("DELETE /api/communication/broadcasts/{id}", campaignHandler.DeleteBroadcast)
	}

	return mux
}
