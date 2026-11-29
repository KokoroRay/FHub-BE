package handlers_test

import (
	"bytes"
	"net/http"
	"net/http/httptest"
	"testing"

	"github.com/fhub/interaction-service/internal/adapters/handlers"
	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/stretchr/testify/assert"
	"gorm.io/gorm"
)

func TestBadgeAndReputationHandlers_ExtraCoverage(t *testing.T) {
	// BadgeHandler uncovered endpoints: AwardManual, RevokeBadge, GetMyBadges, EvaluateBadges/GetUserBadges error paths
	bSvc := &MockBadgeService{
		evalResult:    &domain.BadgeEvaluationResult{UserId: 1},
		userBadgesRes: []domain.UserBadgeResponse{{UserBadgeId: 1, BadgeCode: "GOLD"}},
	}
	bh := handlers.NewBadgeHandler(bSvc)

	// EvaluateBadges: short path, invalid id, service error, success
	rr := httptest.NewRecorder()
	bh.EvaluateBadges(rr, httptest.NewRequest(http.MethodPost, "/api/badges", nil))
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	rr = httptest.NewRecorder()
	bh.EvaluateBadges(rr, httptest.NewRequest(http.MethodPost, "/api/badges/evaluate/abc", nil))
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	bSvc.evalErr = domain.ErrNotFound
	rr = httptest.NewRecorder()
	bh.EvaluateBadges(rr, httptest.NewRequest(http.MethodPost, "/api/badges/evaluate/5", nil))
	assert.Equal(t, http.StatusNotFound, rr.Code)

	bSvc.evalErr = nil
	rr = httptest.NewRecorder()
	bh.EvaluateBadges(rr, httptest.NewRequest(http.MethodPost, "/api/badges/evaluate/5", nil))
	assert.Equal(t, http.StatusOK, rr.Code)

	// GetUserBadges
	rr = httptest.NewRecorder()
	bh.GetUserBadges(rr, httptest.NewRequest(http.MethodGet, "/api/users", nil))
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	rr = httptest.NewRecorder()
	bh.GetUserBadges(rr, httptest.NewRequest(http.MethodGet, "/api/users/bad/badges", nil))
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	rr = httptest.NewRecorder()
	bh.GetUserBadges(rr, httptest.NewRequest(http.MethodGet, "/api/users/5/badges", nil))
	assert.Equal(t, http.StatusOK, rr.Code)

	// AwardManual
	rr = httptest.NewRecorder()
	bh.AwardManual(rr, httptest.NewRequest(http.MethodPost, "/api/admin/badges/award", bytes.NewBufferString("{bad")))
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	req := httptest.NewRequest(http.MethodPost, "/api/admin/badges/award", bytes.NewBufferString(`{"user_id":5,"badge_code":"GOLD"}`))
	req.Header.Set("X-User-Id", "1")
	rr = httptest.NewRecorder()
	bh.AwardManual(rr, req)
	assert.Equal(t, http.StatusCreated, rr.Code)

	// RevokeBadge
	rr = httptest.NewRecorder()
	bh.RevokeBadge(rr, httptest.NewRequest(http.MethodPost, "/api/admin/badges", nil))
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	rr = httptest.NewRecorder()
	bh.RevokeBadge(rr, httptest.NewRequest(http.MethodPost, "/api/admin/badges/revoke/bad", nil))
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	req = httptest.NewRequest(http.MethodPost, "/api/admin/badges/revoke/12", bytes.NewBufferString(`{"reason":"test"}`))
	req.Header.Set("X-User-Id", "1")
	rr = httptest.NewRecorder()
	bh.RevokeBadge(rr, req)
	assert.Equal(t, http.StatusOK, rr.Code)

	// GetMyBadges
	rr = httptest.NewRecorder()
	bh.GetMyBadges(rr, httptest.NewRequest(http.MethodGet, "/api/interactions/me/badges", nil))
	assert.Equal(t, http.StatusUnauthorized, rr.Code)

	req = httptest.NewRequest(http.MethodGet, "/api/interactions/me/badges", nil)
	req.Header.Set("X-User-Id", "5")
	rr = httptest.NewRecorder()
	bh.GetMyBadges(rr, req)
	assert.Equal(t, http.StatusOK, rr.Code)

	// ReputationHandler: GetAccount, GetHistory, ProcessEvent error mappings
	rSvc := &MockReputationService{
		accountResult: &domain.EngagementAccountResponse{UserId: 5, ReputationScore: 100},
		processResult: &domain.ReputationTransactionResponse{TransactionId: 1, PointsDelta: 10},
	}
	rh := handlers.NewReputationHandler(rSvc)

	for _, domErr := range []error{
		domain.ErrRuleNotFound,
		domain.ErrInvalidInput,
		domain.ErrForbidden,
		domain.ErrDailyLimitExceeded,
		domain.ErrDuplicateEvent,
		domain.ErrUnauthorized,
		domain.ErrInternal,
	} {
		rSvc.processErr = domErr
		req = httptest.NewRequest(http.MethodPost, "/api/reputation/events", bytes.NewBufferString(`{"rule_code":"UPVOTE"}`))
		req.Header.Set("X-User-Id", "5")
		rr = httptest.NewRecorder()
		rh.ProcessEvent(rr, req)
		assert.GreaterOrEqual(t, rr.Code, 400)
	}
	rSvc.processErr = nil
	rr = httptest.NewRecorder()
	rh.ProcessEvent(rr, httptest.NewRequest(http.MethodPost, "/api/reputation/events", bytes.NewBufferString("{bad")))
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	// GetAccount
	rr = httptest.NewRecorder()
	rh.GetAccount(rr, httptest.NewRequest(http.MethodGet, "/api/reputation/accounts/bad", nil))
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	rSvc.accountErr = domain.ErrNotFound
	rr = httptest.NewRecorder()
	rh.GetAccount(rr, httptest.NewRequest(http.MethodGet, "/api/reputation/accounts/5", nil))
	assert.Equal(t, http.StatusNotFound, rr.Code)

	rSvc.accountErr = nil
	rr = httptest.NewRecorder()
	rh.GetAccount(rr, httptest.NewRequest(http.MethodGet, "/api/reputation/accounts/5", nil))
	assert.Equal(t, http.StatusOK, rr.Code)

	// GetHistory
	rr = httptest.NewRecorder()
	rh.GetHistory(rr, httptest.NewRequest(http.MethodGet, "/api/reputation/history/bad", nil))
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	rr = httptest.NewRecorder()
	rh.GetHistory(rr, httptest.NewRequest(http.MethodGet, "/api/reputation/history/5?limit=10&offset=5", nil))
	assert.Equal(t, http.StatusOK, rr.Code)
}

func TestRouterAndCORS_FullWiring(t *testing.T) {
	// Pass a non-nil stub *gorm.DB to cover default repo/service wiring branch in SetupRouterWithBookmark
	router := handlers.SetupRouter(&gorm.DB{}, nil, nil, nil, nil)

	// Health check + allowed origin CORS
	req := httptest.NewRequest(http.MethodGet, "/health", nil)
	req.Header.Set("Origin", "https://fhub.com.vn")
	rr := httptest.NewRecorder()
	router.ServeHTTP(rr, req)
	assert.Equal(t, http.StatusOK, rr.Code)
	assert.Equal(t, "https://fhub.com.vn", rr.Header().Get("Access-Control-Allow-Origin"))

	// Subdomain wildcard + OPTIONS preflight
	req = httptest.NewRequest(http.MethodOptions, "/api/bookmarks", nil)
	req.Header.Set("Origin", "https://staging.fhub.com.vn")
	rr = httptest.NewRecorder()
	router.ServeHTTP(rr, req)
	assert.Equal(t, http.StatusOK, rr.Code)
}
