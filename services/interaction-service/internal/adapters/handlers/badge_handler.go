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

type BadgeHandler struct {
	badgeService ports.IBadgeService
}

func NewBadgeHandler(badgeService ports.IBadgeService) *BadgeHandler {
	return &BadgeHandler{badgeService: badgeService}
}

func (h *BadgeHandler) RegisterRoutes(mux *http.ServeMux) {
	mux.HandleFunc("POST /api/admin/badges", h.CreateBadge)
	mux.HandleFunc("GET /api/admin/badges", h.GetBadgesList)
	mux.HandleFunc("GET /api/admin/badges/{id}", h.GetBadgeByID)
	mux.HandleFunc("PUT /api/admin/badges/{id}", h.UpdateBadge)
	mux.HandleFunc("DELETE /api/admin/badges/{id}", h.DeleteBadge)
}

func (h *BadgeHandler) CreateBadge(w http.ResponseWriter, r *http.Request) {
	var req domain.CreateBadgeRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		h.respondError(w, http.StatusBadRequest, "Invalid JSON payload")
		return
	}

	badge, err := h.badgeService.CreateBadge(r.Context(), &req)
	if err != nil {
		h.handleError(w, err)
		return
	}

	h.respondJSON(w, http.StatusCreated, badge)
}

func (h *BadgeHandler) GetBadgesList(w http.ResponseWriter, r *http.Request) {
	search := r.URL.Query().Get("search")
	activeQuery := r.URL.Query().Get("is_active")

	var isActive *bool
	if activeQuery != "" {
		parsedBool, err := strconv.ParseBool(activeQuery)
		if err == nil {
			isActive = &parsedBool
		}
	}

	badges, err := h.badgeService.GetBadgesList(r.Context(), search, isActive)
	if err != nil {
		h.handleError(w, err)
		return
	}

	if badges == nil {
		badges = []domain.Badge{}
	}

	h.respondJSON(w, http.StatusOK, badges)
}

func (h *BadgeHandler) GetBadgeByID(w http.ResponseWriter, r *http.Request) {
	idStr := r.PathValue("id")
	if idStr == "" {
		idStr = strings.TrimPrefix(r.URL.Path, "/api/admin/badges/")
	}

	id, err := strconv.Atoi(idStr)
	if err != nil || id <= 0 {
		h.respondError(w, http.StatusBadRequest, "Invalid badge ID")
		return
	}

	badge, err := h.badgeService.GetBadgeByID(r.Context(), id)
	if err != nil {
		h.handleError(w, err)
		return
	}

	h.respondJSON(w, http.StatusOK, badge)
}

func (h *BadgeHandler) UpdateBadge(w http.ResponseWriter, r *http.Request) {
	idStr := r.PathValue("id")
	if idStr == "" {
		idStr = strings.TrimPrefix(r.URL.Path, "/api/admin/badges/")
	}

	id, err := strconv.Atoi(idStr)
	if err != nil || id <= 0 {
		h.respondError(w, http.StatusBadRequest, "Invalid badge ID")
		return
	}

	var req domain.UpdateBadgeRequest
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		h.respondError(w, http.StatusBadRequest, "Invalid JSON payload")
		return
	}

	badge, err := h.badgeService.UpdateBadge(r.Context(), id, &req)
	if err != nil {
		h.handleError(w, err)
		return
	}

	h.respondJSON(w, http.StatusOK, badge)
}

func (h *BadgeHandler) DeleteBadge(w http.ResponseWriter, r *http.Request) {
	idStr := r.PathValue("id")
	if idStr == "" {
		idStr = strings.TrimPrefix(r.URL.Path, "/api/admin/badges/")
	}

	id, err := strconv.Atoi(idStr)
	if err != nil || id <= 0 {
		h.respondError(w, http.StatusBadRequest, "Invalid badge ID")
		return
	}

	if err := h.badgeService.DeleteBadge(r.Context(), id); err != nil {
		h.handleError(w, err)
		return
	}

	w.WriteHeader(http.StatusNoContent)
}

func (h *BadgeHandler) handleError(w http.ResponseWriter, err error) {
	switch {
	case errors.Is(err, domain.ErrBadgeNotFound):
		h.respondError(w, http.StatusNotFound, err.Error())
	case errors.Is(err, domain.ErrBadgeCodeExists), errors.Is(err, domain.ErrBadgeNameExists), errors.Is(err, domain.ErrBadgeInUse):
		h.respondError(w, http.StatusConflict, err.Error())
	case errors.Is(err, domain.ErrInvalidInput):
		h.respondError(w, http.StatusBadRequest, err.Error())
	default:
		h.respondError(w, http.StatusInternalServerError, "An unexpected server error occurred")
	}
}

func (h *BadgeHandler) respondJSON(w http.ResponseWriter, status int, data interface{}) {
	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(status)
	_ = json.NewEncoder(w).Encode(data)
}

func (h *BadgeHandler) respondError(w http.ResponseWriter, status int, message string) {
	h.respondJSON(w, status, map[string]string{"error": message})
}
