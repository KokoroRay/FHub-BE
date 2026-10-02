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

// MockReputationService
type MockReputationService struct {
	processResult *domain.ReputationTransactionResponse
	processErr    error
	accountResult *domain.EngagementAccountResponse
	accountErr    error
	rulesResult   []domain.ReputationRuleResponse
	ruleResult    *domain.ReputationRuleResponse
	ruleErr       error
}

func (m *MockReputationService) ProcessEvent(ctx context.Context, req domain.ProcessReputationEventRequest) (*domain.ReputationTransactionResponse, error) {
	return m.processResult, m.processErr
}
func (m *MockReputationService) GetAccountByUserId(ctx context.Context, userId int64) (*domain.EngagementAccountResponse, error) {
	return m.accountResult, m.accountErr
}
func (m *MockReputationService) GetHistory(ctx context.Context, userId int64, limit int, offset int) (*domain.ReputationHistoryResponse, error) {
	return &domain.ReputationHistoryResponse{UserId: userId, CurrentScore: 50, Total: 1}, nil
}
func (m *MockReputationService) CreateRule(ctx context.Context, req domain.CreateReputationRuleRequest) (*domain.ReputationRuleResponse, error) {
	return &domain.ReputationRuleResponse{RuleId: 1, RuleCode: req.RuleCode, RuleName: req.RuleName}, nil
}
func (m *MockReputationService) ListRules(ctx context.Context) ([]domain.ReputationRuleResponse, error) {
	return m.rulesResult, nil
}
func (m *MockReputationService) GetRuleById(ctx context.Context, id int64) (*domain.ReputationRuleResponse, error) {
	return m.ruleResult, m.ruleErr
}

// MockBadgeService
type MockBadgeService struct {
	evalResult    *domain.BadgeEvaluationResult
	evalErr       error
	badgesResult  []domain.BadgeResponse
	userBadgesRes []domain.UserBadgeResponse
}

func (m *MockBadgeService) EvaluateAndAward(ctx context.Context, userId int64) (*domain.BadgeEvaluationResult, error) {
	return m.evalResult, m.evalErr
}
func (m *MockBadgeService) AwardManual(ctx context.Context, adminId int64, req domain.AwardBadgeRequest) (*domain.UserBadgeResponse, error) {
	return &domain.UserBadgeResponse{UserBadgeId: 1, UserId: req.UserId, BadgeCode: req.BadgeCode}, nil
}
func (m *MockBadgeService) RevokeBadge(ctx context.Context, adminId int64, req domain.RevokeBadgeRequest) error {
	return nil
}
func (m *MockBadgeService) GetUserBadges(ctx context.Context, userId int64) ([]domain.UserBadgeResponse, error) {
	return m.userBadgesRes, nil
}
func (m *MockBadgeService) CreateBadge(ctx context.Context, req domain.CreateBadgeRequest) (*domain.BadgeResponse, error) {
	return &domain.BadgeResponse{BadgeId: 1, BadgeCode: req.BadgeCode, BadgeName: req.BadgeName}, nil
}
func (m *MockBadgeService) ListBadges(ctx context.Context) ([]domain.BadgeResponse, error) {
	return m.badgesResult, nil
}

func TestRouter_HealthEndpoint(t *testing.T) {
	router := handlers.SetupRouter(nil, nil, nil, nil)
	req := httptest.NewRequest("GET", "/health", nil)
	w := httptest.NewRecorder()

	router.ServeHTTP(w, req)
	if w.Code != http.StatusOK {
		t.Errorf("expected 200, got %d", w.Code)
	}
}

func TestReputationHandler_ProcessEvent_Endpoint(t *testing.T) {
	repMock := &MockReputationService{
		processResult: &domain.ReputationTransactionResponse{
			TransactionId: 1,
			UserId:        1,
			RuleCode:      "POST_UPVOTED",
			PointsDelta:   10,
			NewReputation: 10,
			CreatedAt:     time.Now(),
		},
	}
	router := handlers.SetupRouter(nil, nil, repMock, nil)

	payload := domain.ProcessReputationEventRequest{
		UserId:   1,
		RuleCode: "POST_UPVOTED",
	}
	body, _ := json.Marshal(payload)
	req := httptest.NewRequest("POST", "/api/reputation/events", bytes.NewReader(body))
	req.Header.Set("Content-Type", "application/json")
	w := httptest.NewRecorder()

	router.ServeHTTP(w, req)
	if w.Code != http.StatusOK {
		t.Fatalf("expected 200, got %d, body: %s", w.Code, w.Body.String())
	}
}

func TestReputationHandler_UC29_Endpoints(t *testing.T) {
	repMock := &MockReputationService{
		rulesResult: []domain.ReputationRuleResponse{
			{RuleId: 1, RuleCode: "POST_UPVOTED", RuleName: "Post Upvoted", PointsDelta: 10, IsActive: true},
		},
		ruleResult: &domain.ReputationRuleResponse{
			RuleId: 1, RuleCode: "POST_UPVOTED", RuleName: "Post Upvoted", PointsDelta: 10, IsActive: true,
		},
	}
	router := handlers.SetupRouter(nil, nil, repMock, nil)

	// UC29.1: List Rules
	reqList := httptest.NewRequest("GET", "/api/reputation/rules", nil)
	wList := httptest.NewRecorder()
	router.ServeHTTP(wList, reqList)
	if wList.Code != http.StatusOK {
		t.Errorf("expected 200, got %d", wList.Code)
	}

	// UC29.2: Rule Detail
	reqDetail := httptest.NewRequest("GET", "/api/reputation/rules/1", nil)
	wDetail := httptest.NewRecorder()
	router.ServeHTTP(wDetail, reqDetail)
	if wDetail.Code != http.StatusOK {
		t.Errorf("expected 200, got %d", wDetail.Code)
	}
}

func TestBadgeHandler_EvaluateAndUserBadges(t *testing.T) {
	badgeMock := &MockBadgeService{
		evalResult: &domain.BadgeEvaluationResult{
			UserId:       5,
			CurrentKarma: 100,
			NewBadgesAwarded: []domain.UserBadgeResponse{
				{UserBadgeId: 1, UserId: 5, BadgeCode: "KARMA_BRONZE"},
			},
		},
		userBadgesRes: []domain.UserBadgeResponse{
			{UserBadgeId: 1, UserId: 5, BadgeCode: "KARMA_BRONZE"},
		},
	}
	router := handlers.SetupRouter(nil, nil, nil, badgeMock)

	// 19.8 Evaluate Badges
	reqEval := httptest.NewRequest("POST", "/api/badges/evaluate/5", nil)
	wEval := httptest.NewRecorder()
	router.ServeHTTP(wEval, reqEval)
	if wEval.Code != http.StatusOK {
		t.Errorf("expected 200, got %d", wEval.Code)
	}

	// Get User Badges
	reqBadges := httptest.NewRequest("GET", "/api/users/5/badges", nil)
	wBadges := httptest.NewRecorder()
	router.ServeHTTP(wBadges, reqBadges)
	if wBadges.Code != http.StatusOK {
		t.Errorf("expected 200, got %d", wBadges.Code)
	}
}
