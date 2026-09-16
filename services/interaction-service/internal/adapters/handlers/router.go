package handlers

import (
	"encoding/json"
	"net/http"
)

func SetupRouter(badgeHandler *BadgeHandler) http.Handler {
	mux := http.NewServeMux()

	mux.HandleFunc("GET /health", func(w http.ResponseWriter, r *http.Request) {
		w.Header().Set("Content-Type", "application/json")
		w.WriteHeader(http.StatusOK)
		json.NewEncoder(w).Encode(map[string]string{
			"status":  "healthy",
			"service": "interaction-service",
		})
	})

	if badgeHandler != nil {
		badgeHandler.RegisterRoutes(mux)
	}

	return mux
}

