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

type BookmarkHandler struct {
	bookmarkService ports.IBookmarkService
}

func NewBookmarkHandler(s ports.IBookmarkService) *BookmarkHandler {
	return &BookmarkHandler{
		bookmarkService: s,
	}
}

// extractUserId is a mock function since authentication middleware is usually in place
// In this project, if user id is passed via headers, we'll extract it here (e.g., X-User-Id).
// Otherwise we just hardcode 1 for test, or parse from query/header.
// Let's assume there's a header "X-User-Id".
func extractUserId(r *http.Request) (int64, error) {
	userIdStr := r.Header.Get("X-User-Id")
	if userIdStr == "" {
		// fallback for easy postman testing without auth
		userIdStr = "1"
	}
	userId, err := strconv.ParseInt(userIdStr, 10, 64)
	if err != nil {
		return 0, errors.New("invalid user id header")
	}
	return userId, nil
}

func extractUserRole(r *http.Request) string {
	if role := r.Header.Get("X-User-Role"); role != "" {
		return strings.TrimSpace(role)
	}
	if role := r.Header.Get("X-Role"); role != "" {
		return strings.TrimSpace(role)
	}
	return ""
}

func respondWithError(w http.ResponseWriter, code int, message string) {
	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(code)
	json.NewEncoder(w).Encode(map[string]string{"error": message})
}

func respondWithJSON(w http.ResponseWriter, code int, payload interface{}) {
	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(code)
	json.NewEncoder(w).Encode(payload)
}

func handleDomainError(w http.ResponseWriter, err error) {
	switch err {
	case domain.ErrNotFound:
		respondWithError(w, http.StatusNotFound, err.Error())
	case domain.ErrDuplicateBookmark:
		respondWithError(w, http.StatusConflict, err.Error())
	case domain.ErrInvalidInput:
		respondWithError(w, http.StatusBadRequest, err.Error())
	case domain.ErrUnauthorized:
		respondWithError(w, http.StatusUnauthorized, err.Error())
	default:
		respondWithError(w, http.StatusInternalServerError, domain.ErrInternal.Error())
	}
}

func (h *BookmarkHandler) AddBookmark(w http.ResponseWriter, r *http.Request) {
	userId, err := extractUserId(r)
	if err != nil {
		respondWithError(w, http.StatusUnauthorized, "Unauthorized")
		return
	}

	var req domain.AddBookmarkRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		respondWithError(w, http.StatusBadRequest, "Invalid request payload")
		return
	}

	resp, err := h.bookmarkService.AddBookmark(r.Context(), userId, req)
	if err != nil {
		handleDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusCreated, resp)
}

func (h *BookmarkHandler) RemoveBookmark(w http.ResponseWriter, r *http.Request) {
	userId, err := extractUserId(r)
	if err != nil {
		respondWithError(w, http.StatusUnauthorized, "Unauthorized")
		return
	}

	// Assuming URL is /api/bookmarks/{id}
	// Note: go 1.22 has enhanced mux routing allowing PathValue("id")
	pathParts := strings.Split(r.URL.Path, "/")
	if len(pathParts) < 4 { // /api/bookmarks/{id} -> ["", "api", "bookmarks", "123"]
		respondWithError(w, http.StatusBadRequest, "Invalid bookmark ID in URL")
		return
	}
	bookmarkIdStr := pathParts[3]
	bookmarkId, err := strconv.ParseInt(bookmarkIdStr, 10, 64)
	if err != nil {
		respondWithError(w, http.StatusBadRequest, "Invalid bookmark ID format")
		return
	}

	err = h.bookmarkService.RemoveBookmark(r.Context(), userId, bookmarkId)
	if err != nil {
		handleDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, map[string]string{"message": "Bookmark removed successfully"})
}

func (h *BookmarkHandler) ViewOrFilterBookmarks(w http.ResponseWriter, r *http.Request) {
	userId, err := extractUserId(r)
	if err != nil {
		respondWithError(w, http.StatusUnauthorized, "Unauthorized")
		return
	}

	// Check if this is a filter request: /api/bookmarks/filter?type=Article
	if strings.Contains(r.URL.Path, "/filter") {
		targetType := r.URL.Query().Get("type")
		if targetType == "" {
			respondWithError(w, http.StatusBadRequest, "Missing 'type' query parameter")
			return
		}

		resp, err := h.bookmarkService.FilterBookmarksByType(r.Context(), userId, targetType)
		if err != nil {
			handleDomainError(w, err)
			return
		}
		respondWithJSON(w, http.StatusOK, resp)
		return
	}

	// Default view list: /api/bookmarks
	resp, err := h.bookmarkService.ViewBookmarksList(r.Context(), userId)
	if err != nil {
		handleDomainError(w, err)
		return
	}
	respondWithJSON(w, http.StatusOK, resp)
}
