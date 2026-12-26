package handlers

import (
	"bytes"
	"encoding/json"
	"errors"
	"fmt"
	"net/http"
	"os"
	"strconv"
	"strings"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
)

// VoteHandler xử lý các HTTP request bình chọn (vote) và thống kê vote
type VoteHandler struct {
	voteService ports.IVoteService
}

// NewVoteHandler khởi tạo VoteHandler
func NewVoteHandler(s ports.IVoteService) *VoteHandler {
	return &VoteHandler{voteService: s}
}

// handleVoteDomainError ánh xạ lỗi nghiệp vụ vote sang mã trạng thái HTTP
func handleVoteDomainError(w http.ResponseWriter, err error) {
	switch {
	case errors.Is(err, domain.ErrInvalidInput):
		respondWithError(w, http.StatusBadRequest, err.Error())
	case errors.Is(err, domain.ErrNotFound):
		respondWithError(w, http.StatusNotFound, err.Error())
	case errors.Is(err, domain.ErrUnauthorized):
		respondWithError(w, http.StatusUnauthorized, err.Error())
	case errors.Is(err, domain.ErrForbidden), errors.Is(err, domain.ErrSelfVoteNotAllowed):
		respondWithError(w, http.StatusForbidden, err.Error())
	case errors.Is(err, domain.ErrAccountDeactivated):
		respondWithError(w, http.StatusForbidden, err.Error())
	default:
		respondWithError(w, http.StatusInternalServerError, domain.ErrInternal.Error())
	}
}

// GetMyVotes xử lý GET /api/interactions/me/votes để lấy lịch sử vote của người dùng hiện tại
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

// ProcessVote xử lý PUT /api/votes để tạo, đổi chiều hoặc hủy (toggle off) lượt vote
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

	go broadcastVoteRoomUpdate(req.TargetType, req.TargetId, result)
	respondWithJSON(w, http.StatusOK, result)
}

// RemoveVote xử lý DELETE /api/votes/{targetType}/{targetId} để thu hồi vote đang hoạt động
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

	go broadcastVoteRoomUpdate(targetType, targetId, map[string]interface{}{"removed": true})
	respondWithJSON(w, http.StatusOK, map[string]string{"message": "Vote removed successfully"})
}

// GetVoteStats xử lý GET /api/votes/stats/{targetType}/{targetId} để lấy thống kê upvote/downvote
func (h *VoteHandler) GetVoteStats(w http.ResponseWriter, r *http.Request) {
	// Cho phép khách chưa đăng nhập vẫn xem được thống kê với userId = 0
	userId, _ := extractUserId(r)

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

var voteRealtimeHTTPClient = &http.Client{Timeout: 3 * time.Second}

// broadcastVoteRoomUpdate đẩy sự kiện cập nhật vote theo thời gian thực tới room của bài viết
func broadcastVoteRoomUpdate(targetType string, targetID int64, voteData interface{}) {
	normalizedType := strings.ToUpper(strings.TrimSpace(targetType))
	if normalizedType == "" || targetID <= 0 {
		return
	}

	commURL := strings.TrimSpace(os.Getenv("COMMUNICATION_SERVICE_URL"))
	if commURL == "" {
		commURL = "http://communication-service:8080"
	}
	commURL = strings.TrimRight(commURL, "/")

	body := map[string]interface{}{
		"type":  "POST_LIVE_UPDATE",
		"scope": "ROOM",
		"room":  fmt.Sprintf("post:%s:%d", normalizedType, targetID),
		"payload": map[string]interface{}{
			"action":     "VOTE_UPDATED",
			"targetType": normalizedType,
			"targetId":   targetID,
			"vote":       voteData,
		},
	}

	raw, err := json.Marshal(body)
	if err != nil {
		return
	}

	req, err := http.NewRequest(http.MethodPost, commURL+"/api/communication/internal/events", bytes.NewReader(raw))
	if err != nil {
		return
	}
	req.Header.Set("Content-Type", "application/json")

	resp, err := voteRealtimeHTTPClient.Do(req)
	if err == nil && resp != nil {
		_ = resp.Body.Close()
	}
}
