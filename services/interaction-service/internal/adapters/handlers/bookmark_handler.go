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

// extractUserId extracts the authenticated student ID from the X-User-Id request header
func extractUserId(r *http.Request) (int64, error) {
	userIdStr := strings.TrimSpace(r.Header.Get("X-User-Id"))
	if userIdStr == "" {
		return 0, domain.ErrUnauthorized
	}
	userId, err := strconv.ParseInt(userIdStr, 10, 64)
	if err != nil || userId <= 0 {
		return 0, domain.ErrUnauthorized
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
	switch {
	case errors.Is(err, domain.ErrNotFound):
		respondWithError(w, http.StatusNotFound, err.Error())
	case errors.Is(err, domain.ErrDuplicateBookmark):
		respondWithError(w, http.StatusConflict, err.Error())
	case errors.Is(err, domain.ErrInvalidInput):
		respondWithError(w, http.StatusBadRequest, err.Error())
	case errors.Is(err, domain.ErrUnauthorized):
		respondWithError(w, http.StatusUnauthorized, err.Error())
	case errors.Is(err, domain.ErrForbidden):
		respondWithError(w, http.StatusForbidden, err.Error())
	default:
		respondWithError(w, http.StatusInternalServerError, domain.ErrInternal.Error())
	}
}

// AddBookmark handles POST /api/bookmarks
func (h *BookmarkHandler) AddBookmark(w http.ResponseWriter, r *http.Request) {
	userId, err := extractUserId(r)
	if err != nil {
		respondWithError(w, http.StatusUnauthorized, "Unauthorized: missing or invalid X-User-Id header")
		return
	}

	if r.Body == nil {
		respondWithError(w, http.StatusBadRequest, "Invalid request payload: body is required")
		return
	}

	var req domain.AddBookmarkRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		respondWithError(w, http.StatusBadRequest, "Invalid request payload: malformed JSON")
		return
	}

	resp, err := h.bookmarkService.AddBookmark(r.Context(), userId, req)
	if err != nil {
		handleDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusCreated, resp)
}

// RemoveBookmark handles DELETE /api/bookmarks/{id}
func (h *BookmarkHandler) RemoveBookmark(w http.ResponseWriter, r *http.Request) {
	userId, err := extractUserId(r)
	if err != nil {
		respondWithError(w, http.StatusUnauthorized, "Unauthorized: missing or invalid X-User-Id header")
		return
	}

	bookmarkIdStr := r.PathValue("id")
	if bookmarkIdStr == "" {
		parts := strings.Split(strings.Trim(r.URL.Path, "/"), "/")
		if len(parts) > 0 {
			bookmarkIdStr = parts[len(parts)-1]
		}
	}

	bookmarkId, err := strconv.ParseInt(bookmarkIdStr, 10, 64)
	if err != nil || bookmarkId <= 0 {
		respondWithError(w, http.StatusBadRequest, "Invalid bookmark ID: must be a positive integer")
		return
	}

	err = h.bookmarkService.RemoveBookmark(r.Context(), userId, bookmarkId)
	if err != nil {
		handleDomainError(w, err)
		return
	}

	respondWithJSON(w, http.StatusOK, map[string]string{"message": "Bookmark removed successfully"})
}

// ViewOrFilterBookmarks handles GET /api/bookmarks and GET /api/bookmarks/filter?type=...
func (h *BookmarkHandler) ViewOrFilterBookmarks(w http.ResponseWriter, r *http.Request) {
	userId, err := extractUserId(r)
	if err != nil {
		respondWithError(w, http.StatusUnauthorized, "Unauthorized: missing or invalid X-User-Id header")
		return
	}

	targetType := r.URL.Query().Get("type")
	// If route is /filter or query param "type" is provided, treat as filter request
	if strings.Contains(r.URL.Path, "/filter") || targetType != "" {
		if strings.TrimSpace(targetType) == "" {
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
