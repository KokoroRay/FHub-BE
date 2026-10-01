package handlers

import (
	"encoding/json"
	"net/http"

	"github.com/fhub/interaction-service/internal/adapters/repositories"
	"github.com/fhub/interaction-service/internal/core/services"
	"gorm.io/gorm"
)

func SetupRouter(db *gorm.DB) http.Handler {
	mux := http.NewServeMux()

	mux.HandleFunc("GET /health", func(w http.ResponseWriter, r *http.Request) {
		w.Header().Set("Content-Type", "application/json")
		w.WriteHeader(http.StatusOK)
		json.NewEncoder(w).Encode(map[string]string{
			"status":  "healthy",
			"service": "interaction-service",
		})
	})

	if db != nil {
		bookmarkRepo := repositories.NewBookmarkRepository(db)
		targetRepo := repositories.NewEngagementTargetRepository(db)
		accountRepo := repositories.NewEngagementAccountRepository(db)

		bookmarkService := services.NewBookmarkService(bookmarkRepo, targetRepo, accountRepo)
		bookmarkHandler := NewBookmarkHandler(bookmarkService)

		// Note: using Go 1.22 routing pattern
		mux.HandleFunc("POST /api/bookmarks", bookmarkHandler.AddBookmark)
		mux.HandleFunc("DELETE /api/bookmarks/{id}", bookmarkHandler.RemoveBookmark)
		mux.HandleFunc("GET /api/bookmarks/filter", bookmarkHandler.ViewOrFilterBookmarks)
		mux.HandleFunc("GET /api/bookmarks", bookmarkHandler.ViewOrFilterBookmarks)
	}

	return mux
}
