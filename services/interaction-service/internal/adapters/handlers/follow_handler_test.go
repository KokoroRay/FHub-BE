package handlers_test

import (
	"context"
	"errors"
	"net/http"
	"net/http/httptest"
	"testing"

	"github.com/fhub/interaction-service/internal/adapters/handlers"
	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/services"
	"github.com/stretchr/testify/assert"
)

type mockFollowService struct {
	followErr    error
	unfollowErr  error
	statusRes    *domain.FollowStatusResponse
	statusErr    error
	statsRes     *domain.FollowStatsResponse
	statsErr     error
	followersRes *domain.FollowListResponse
	followersErr error
	followingRes *domain.FollowListResponse
	followingErr error
}

func (m *mockFollowService) FollowUser(ctx context.Context, currentUserId int64, targetUserId int64) error {
	return m.followErr
}
func (m *mockFollowService) UnfollowUser(ctx context.Context, currentUserId int64, targetUserId int64) error {
	return m.unfollowErr
}
func (m *mockFollowService) GetFollowStatus(ctx context.Context, currentUserId int64, targetUserId int64) (*domain.FollowStatusResponse, error) {
	return m.statusRes, m.statusErr
}
func (m *mockFollowService) GetFollowStats(ctx context.Context, currentUserId int64, targetUserId int64) (*domain.FollowStatsResponse, error) {
	return m.statsRes, m.statsErr
}
func (m *mockFollowService) GetFollowers(ctx context.Context, targetUserId int64, page int, pageSize int) (*domain.FollowListResponse, error) {
	return m.followersRes, m.followersErr
}
func (m *mockFollowService) GetFollowing(ctx context.Context, targetUserId int64, page int, pageSize int) (*domain.FollowListResponse, error) {
	return m.followingRes, m.followingErr
}

func TestFollowHandler_AllEndpoints(t *testing.T) {
	svc := &mockFollowService{
		statusRes:    &domain.FollowStatusResponse{TargetUserId: 2, IsFollowing: true},
		statsRes:     &domain.FollowStatsResponse{UserId: 2, FollowersCount: 10, FollowingCount: 4, IsFollowing: true},
		followersRes: &domain.FollowListResponse{TotalCount: 1, Page: 2, PageSize: 10},
		followingRes: &domain.FollowListResponse{TotalCount: 1, Page: 2, PageSize: 10},
	}
	h := handlers.NewFollowHandler(svc)

	// FollowUser: unauthorized, invalid id, self-follow, internal error, success
	req := httptest.NewRequest(http.MethodPost, "/api/interactions/users/2/follow", nil)
	req.SetPathValue("id", "2")
	rr := httptest.NewRecorder()
	h.FollowUser(rr, req)
	assert.Equal(t, http.StatusUnauthorized, rr.Code)

	req = httptest.NewRequest(http.MethodPost, "/api/interactions/users/bad/follow", nil)
	req.Header.Set("X-User-Id", "1")
	req.SetPathValue("id", "bad")
	rr = httptest.NewRecorder()
	h.FollowUser(rr, req)
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	svc.followErr = services.ErrCannotFollowSelf
	req = httptest.NewRequest(http.MethodPost, "/api/interactions/users/1/follow", nil)
	req.Header.Set("X-User-Id", "1")
	req.SetPathValue("id", "1")
	rr = httptest.NewRecorder()
	h.FollowUser(rr, req)
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	svc.followErr = errors.New("db")
	rr = httptest.NewRecorder()
	h.FollowUser(rr, req)
	assert.Equal(t, http.StatusInternalServerError, rr.Code)

	svc.followErr = nil
	req.SetPathValue("id", "2")
	rr = httptest.NewRecorder()
	h.FollowUser(rr, req)
	assert.Equal(t, http.StatusOK, rr.Code)

	// UnfollowUser: unauthorized, invalid id, error, success
	req = httptest.NewRequest(http.MethodDelete, "/api/interactions/users/2/follow", nil)
	req.SetPathValue("id", "2")
	rr = httptest.NewRecorder()
	h.UnfollowUser(rr, req)
	assert.Equal(t, http.StatusUnauthorized, rr.Code)

	req.Header.Set("X-User-Id", "1")
	req.SetPathValue("id", "0")
	rr = httptest.NewRecorder()
	h.UnfollowUser(rr, req)
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	req.SetPathValue("id", "2")
	svc.unfollowErr = errors.New("db")
	rr = httptest.NewRecorder()
	h.UnfollowUser(rr, req)
	assert.Equal(t, http.StatusInternalServerError, rr.Code)

	svc.unfollowErr = nil
	rr = httptest.NewRecorder()
	h.UnfollowUser(rr, req)
	assert.Equal(t, http.StatusOK, rr.Code)

	// GetFollowStatus
	req = httptest.NewRequest(http.MethodGet, "/api/interactions/users/bad/follow-status", nil)
	req.SetPathValue("id", "bad")
	rr = httptest.NewRecorder()
	h.GetFollowStatus(rr, req)
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	req.SetPathValue("id", "2")
	svc.statusErr = errors.New("db")
	rr = httptest.NewRecorder()
	h.GetFollowStatus(rr, req)
	assert.Equal(t, http.StatusInternalServerError, rr.Code)

	svc.statusErr = nil
	rr = httptest.NewRecorder()
	h.GetFollowStatus(rr, req)
	assert.Equal(t, http.StatusOK, rr.Code)

	// GetFollowStats
	req = httptest.NewRequest(http.MethodGet, "/api/interactions/users/0/follow-stats", nil)
	req.SetPathValue("id", "0")
	rr = httptest.NewRecorder()
	h.GetFollowStats(rr, req)
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	req.SetPathValue("id", "2")
	svc.statsErr = errors.New("db")
	rr = httptest.NewRecorder()
	h.GetFollowStats(rr, req)
	assert.Equal(t, http.StatusInternalServerError, rr.Code)

	svc.statsErr = nil
	rr = httptest.NewRecorder()
	h.GetFollowStats(rr, req)
	assert.Equal(t, http.StatusOK, rr.Code)

	// GetFollowers
	req = httptest.NewRequest(http.MethodGet, "/api/interactions/users/0/followers?page=2&pageSize=10", nil)
	req.SetPathValue("id", "0")
	rr = httptest.NewRecorder()
	h.GetFollowers(rr, req)
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	req.SetPathValue("id", "2")
	svc.followersErr = errors.New("db")
	rr = httptest.NewRecorder()
	h.GetFollowers(rr, req)
	assert.Equal(t, http.StatusInternalServerError, rr.Code)

	svc.followersErr = nil
	rr = httptest.NewRecorder()
	h.GetFollowers(rr, req)
	assert.Equal(t, http.StatusOK, rr.Code)

	// GetFollowing
	req = httptest.NewRequest(http.MethodGet, "/api/interactions/users/0/following?page=2&pageSize=10", nil)
	req.SetPathValue("id", "0")
	rr = httptest.NewRecorder()
	h.GetFollowing(rr, req)
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	req.SetPathValue("id", "2")
	svc.followingErr = errors.New("db")
	rr = httptest.NewRecorder()
	h.GetFollowing(rr, req)
	assert.Equal(t, http.StatusInternalServerError, rr.Code)

	svc.followingErr = nil
	rr = httptest.NewRecorder()
	h.GetFollowing(rr, req)
	assert.Equal(t, http.StatusOK, rr.Code)
}
