package handlers_test

import (
	"bytes"
	"context"
	"encoding/json"
	"net/http"
	"net/http/httptest"
	"testing"
	"time"

	"github.com/fhub/interaction-service/internal/adapters/handlers"
	"github.com/fhub/interaction-service/internal/core/domain"
)

// ─── Mock Vote Service ────────────────────────────────────────────────────────

type MockVoteService struct {
	historyResult []domain.Vote
	historyErr    error

	processResult *domain.VoteResponse
	processErr    error

	removeErr error

	statsResult *domain.VoteStatsResponse
	statsErr    error
}

func (m *MockVoteService) GetUserVoteHistory(ctx context.Context, userId int64) ([]domain.Vote, error) {
	return m.historyResult, m.historyErr
}
func (m *MockVoteService) ProcessVote(ctx context.Context, userId int64, req domain.ProcessVoteRequest) (*domain.VoteResponse, error) {
	return m.processResult, m.processErr
}
func (m *MockVoteService) RemoveVote(ctx context.Context, userId int64, targetType string, targetId int64) error {
	return m.removeErr
}
func (m *MockVoteService) GetVoteStats(ctx context.Context, userId int64, targetType string, targetId int64) (*domain.VoteStatsResponse, error) {
	return m.statsResult, m.statsErr
}

// setupVoteRouter builds a router with the given mock vote service.
func setupVoteRouter(vs *MockVoteService) http.Handler {
	return handlers.SetupRouterWithBookmark(nil, nil, nil, nil, vs, nil)
}

// ─── GET /api/interactions/me/votes ──────────────────────────────────────────

func TestVoteHandler_GetMyVotes_Success(t *testing.T) {
	now := time.Now()
	mock := &MockVoteService{
		historyResult: []domain.Vote{
			{VoteId: 1, VoteValue: 1, CreatedAt: now, UpdatedAt: now},
		},
	}
	router := setupVoteRouter(mock)

	req := httptest.NewRequest("GET", "/api/interactions/me/votes", nil)
	req.Header.Set("X-User-Id", "10")
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusOK {
		t.Fatalf("expected 200, got %d — %s", w.Code, w.Body.String())
	}
}

func TestVoteHandler_GetMyVotes_Unauthorized_MissingHeader(t *testing.T) {
	router := setupVoteRouter(&MockVoteService{})

	req := httptest.NewRequest("GET", "/api/interactions/me/votes", nil)
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusUnauthorized {
		t.Errorf("expected 401, got %d", w.Code)
	}
}

func TestVoteHandler_GetMyVotes_Unauthorized_InvalidUserId(t *testing.T) {
	router := setupVoteRouter(&MockVoteService{})

	req := httptest.NewRequest("GET", "/api/interactions/me/votes", nil)
	req.Header.Set("X-User-Id", "abc")
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusUnauthorized {
		t.Errorf("expected 401, got %d", w.Code)
	}
}

// ─── PUT /api/votes ──────────────────────────────────────────────────────────

func TestVoteHandler_ProcessVote_Upvote_Success(t *testing.T) {
	now := time.Now()
	mock := &MockVoteService{
		processResult: &domain.VoteResponse{
			VoteId: 1, TargetType: "ARTICLE", TargetId: 42, VoteValue: 1, CreatedAt: now, UpdatedAt: now,
		},
	}
	router := setupVoteRouter(mock)

	body, _ := json.Marshal(domain.ProcessVoteRequest{
		TargetType: "ARTICLE", TargetId: 42, VoteValue: 1,
	})
	req := httptest.NewRequest("PUT", "/api/votes", bytes.NewReader(body))
	req.Header.Set("Content-Type", "application/json")
	req.Header.Set("X-User-Id", "10")
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusOK {
		t.Fatalf("expected 200, got %d — %s", w.Code, w.Body.String())
	}
	var resp domain.VoteResponse
	if err := json.Unmarshal(w.Body.Bytes(), &resp); err != nil {
		t.Fatalf("failed to decode response: %v", err)
	}
	if resp.VoteValue != 1 {
		t.Errorf("expected VoteValue=1, got %d", resp.VoteValue)
	}
}

func TestVoteHandler_ProcessVote_Toggle_Off_Returns200WithRevokedAt(t *testing.T) {
	now := time.Now()
	mock := &MockVoteService{
		processResult: &domain.VoteResponse{
			VoteId: 1, TargetType: "ARTICLE", TargetId: 42, VoteValue: 1, RevokedAt: &now, CreatedAt: now, UpdatedAt: now,
		},
	}
	router := setupVoteRouter(mock)

	body, _ := json.Marshal(domain.ProcessVoteRequest{
		TargetType: "ARTICLE", TargetId: 42, VoteValue: 1,
	})
	req := httptest.NewRequest("PUT", "/api/votes", bytes.NewReader(body))
	req.Header.Set("Content-Type", "application/json")
	req.Header.Set("X-User-Id", "10")
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusOK {
		t.Errorf("expected 200, got %d", w.Code)
	}
}

func TestVoteHandler_ProcessVote_MissingBody_Returns400(t *testing.T) {
	router := setupVoteRouter(&MockVoteService{})

	req := httptest.NewRequest("PUT", "/api/votes", nil)
	req.Header.Set("X-User-Id", "10")
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusBadRequest {
		t.Errorf("expected 400, got %d", w.Code)
	}
}

func TestVoteHandler_ProcessVote_InvalidJSON_Returns400(t *testing.T) {
	router := setupVoteRouter(&MockVoteService{})

	req := httptest.NewRequest("PUT", "/api/votes", bytes.NewReader([]byte("{bad-json")))
	req.Header.Set("Content-Type", "application/json")
	req.Header.Set("X-User-Id", "10")
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusBadRequest {
		t.Errorf("expected 400, got %d", w.Code)
	}
}

func TestVoteHandler_ProcessVote_InvalidInput_Returns400(t *testing.T) {
	mock := &MockVoteService{processErr: domain.ErrInvalidInput}
	router := setupVoteRouter(mock)

	body, _ := json.Marshal(domain.ProcessVoteRequest{
		TargetType: "ARTICLE", TargetId: 42, VoteValue: 99, // invalid value
	})
	req := httptest.NewRequest("PUT", "/api/votes", bytes.NewReader(body))
	req.Header.Set("Content-Type", "application/json")
	req.Header.Set("X-User-Id", "10")
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusBadRequest {
		t.Errorf("expected 400, got %d", w.Code)
	}
}

func TestVoteHandler_ProcessVote_Unauthorized_Returns401(t *testing.T) {
	router := setupVoteRouter(&MockVoteService{})

	body, _ := json.Marshal(domain.ProcessVoteRequest{
		TargetType: "ARTICLE", TargetId: 42, VoteValue: 1,
	})
	req := httptest.NewRequest("PUT", "/api/votes", bytes.NewReader(body))
	req.Header.Set("Content-Type", "application/json")
	// No X-User-Id header
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusUnauthorized {
		t.Errorf("expected 401, got %d", w.Code)
	}
}

func TestVoteHandler_ProcessVote_AccountDeactivated_Returns403(t *testing.T) {
	mock := &MockVoteService{processErr: domain.ErrAccountDeactivated}
	router := setupVoteRouter(mock)

	body, _ := json.Marshal(domain.ProcessVoteRequest{
		TargetType: "ARTICLE", TargetId: 42, VoteValue: 1,
	})
	req := httptest.NewRequest("PUT", "/api/votes", bytes.NewReader(body))
	req.Header.Set("Content-Type", "application/json")
	req.Header.Set("X-User-Id", "10")
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusForbidden {
		t.Errorf("expected 403, got %d", w.Code)
	}
}

// ─── DELETE /api/votes/{targetType}/{targetId} ───────────────────────────────

func TestVoteHandler_RemoveVote_Success(t *testing.T) {
	router := setupVoteRouter(&MockVoteService{removeErr: nil})

	req := httptest.NewRequest("DELETE", "/api/votes/ARTICLE/42", nil)
	req.Header.Set("X-User-Id", "10")
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusOK {
		t.Fatalf("expected 200, got %d — %s", w.Code, w.Body.String())
	}
}

func TestVoteHandler_RemoveVote_NotFound_Returns404(t *testing.T) {
	mock := &MockVoteService{removeErr: domain.ErrNotFound}
	router := setupVoteRouter(mock)

	req := httptest.NewRequest("DELETE", "/api/votes/ARTICLE/999", nil)
	req.Header.Set("X-User-Id", "10")
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusNotFound {
		t.Errorf("expected 404, got %d", w.Code)
	}
}

func TestVoteHandler_RemoveVote_InvalidTargetId_Returns400(t *testing.T) {
	router := setupVoteRouter(&MockVoteService{})

	req := httptest.NewRequest("DELETE", "/api/votes/ARTICLE/abc", nil)
	req.Header.Set("X-User-Id", "10")
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusBadRequest {
		t.Errorf("expected 400, got %d", w.Code)
	}
}

func TestVoteHandler_RemoveVote_Unauthorized_Returns401(t *testing.T) {
	router := setupVoteRouter(&MockVoteService{})

	req := httptest.NewRequest("DELETE", "/api/votes/ARTICLE/42", nil)
	// No X-User-Id
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusUnauthorized {
		t.Errorf("expected 401, got %d", w.Code)
	}
}

// ─── GET /api/votes/stats/{targetType}/{targetId} ────────────────────────────

func TestVoteHandler_GetVoteStats_Success(t *testing.T) {
	myVote := int16(1)
	mock := &MockVoteService{
		statsResult: &domain.VoteStatsResponse{
			TargetType:    "ARTICLE",
			TargetId:      42,
			UpvoteCount:   10,
			DownvoteCount: 2,
			NetScore:      8,
			MyVoteValue:   &myVote,
		},
	}
	router := setupVoteRouter(mock)

	req := httptest.NewRequest("GET", "/api/votes/stats/ARTICLE/42", nil)
	req.Header.Set("X-User-Id", "10")
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusOK {
		t.Fatalf("expected 200, got %d — %s", w.Code, w.Body.String())
	}

	var resp domain.VoteStatsResponse
	if err := json.Unmarshal(w.Body.Bytes(), &resp); err != nil {
		t.Fatalf("failed to decode response: %v", err)
	}
	if resp.UpvoteCount != 10 || resp.DownvoteCount != 2 || resp.NetScore != 8 {
		t.Errorf("unexpected stats: %+v", resp)
	}
	if resp.MyVoteValue == nil || *resp.MyVoteValue != 1 {
		t.Errorf("expected my_vote_value=1, got %v", resp.MyVoteValue)
	}
}

func TestVoteHandler_GetVoteStats_NoVotesYet_Returns200WithZeroes(t *testing.T) {
	mock := &MockVoteService{
		statsResult: &domain.VoteStatsResponse{
			TargetType: "WORKFLOW", TargetId: 5, UpvoteCount: 0, DownvoteCount: 0, NetScore: 0,
		},
	}
	router := setupVoteRouter(mock)

	req := httptest.NewRequest("GET", "/api/votes/stats/WORKFLOW/5", nil)
	req.Header.Set("X-User-Id", "10")
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusOK {
		t.Errorf("expected 200, got %d", w.Code)
	}
}

func TestVoteHandler_GetVoteStats_InvalidTargetType_Returns400(t *testing.T) {
	mock := &MockVoteService{statsErr: domain.ErrInvalidInput}
	router := setupVoteRouter(mock)

	req := httptest.NewRequest("GET", "/api/votes/stats/INVALID_TYPE/42", nil)
	req.Header.Set("X-User-Id", "10")
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusBadRequest {
		t.Errorf("expected 400, got %d", w.Code)
	}
}

func TestVoteHandler_GetVoteStats_InvalidTargetId_Returns400(t *testing.T) {
	router := setupVoteRouter(&MockVoteService{})

	req := httptest.NewRequest("GET", "/api/votes/stats/ARTICLE/not-a-number", nil)
	req.Header.Set("X-User-Id", "10")
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusBadRequest {
		t.Errorf("expected 400, got %d", w.Code)
	}
}

func TestVoteHandler_GetVoteStats_Unauthorized_Returns401(t *testing.T) {
	router := setupVoteRouter(&MockVoteService{})

	req := httptest.NewRequest("GET", "/api/votes/stats/ARTICLE/42", nil)
	// No X-User-Id
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusUnauthorized {
		t.Errorf("expected 401, got %d", w.Code)
	}
}
