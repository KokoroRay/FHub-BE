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
	createRuleErr error
	updateRuleErr error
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
	if m.createRuleErr != nil {
		return nil, m.createRuleErr
	}
	return &domain.ReputationRuleResponse{RuleId: 1, RuleCode: req.RuleCode, RuleName: req.RuleName}, nil
}
func (m *MockReputationService) UpdateRule(ctx context.Context, ruleId int64, req domain.UpdateReputationRuleRequest) (*domain.ReputationRuleResponse, error) {
	if m.updateRuleErr != nil {
		return nil, m.updateRuleErr
	}
	return &domain.ReputationRuleResponse{RuleId: ruleId, RuleName: req.RuleName, PointsDelta: req.PointsDelta}, nil
}
func (m *MockReputationService) ListRules(ctx context.Context, isActive ...*bool) ([]domain.ReputationRuleResponse, error) {
	return m.rulesResult, nil
}
func (m *MockReputationService) GetRuleById(ctx context.Context, id int64) (*domain.ReputationRuleResponse, error) {
	return m.ruleResult, m.ruleErr
}

// MockBadgeService
type MockBadgeService struct {
	evalResult     *domain.BadgeEvaluationResult
	evalErr        error
	badgesResult   []domain.BadgeResponse
	userBadgesRes  []domain.UserBadgeResponse
	createBadgeErr error
	updateBadgeErr error
	deleteBadgeErr error
	badgeResult    *domain.BadgeResponse
	badgeErr       error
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
	if m.createBadgeErr != nil {
		return nil, m.createBadgeErr
	}
	return &domain.BadgeResponse{BadgeId: 1, BadgeCode: req.BadgeCode, BadgeName: req.BadgeName}, nil
}
func (m *MockBadgeService) UpdateBadge(ctx context.Context, badgeId int64, req domain.UpdateBadgeRequest) (*domain.BadgeResponse, error) {
	if m.updateBadgeErr != nil {
		return nil, m.updateBadgeErr
	}
	return &domain.BadgeResponse{BadgeId: badgeId, BadgeName: req.BadgeName}, nil
}
func (m *MockBadgeService) DeleteBadge(ctx context.Context, badgeId int64) error {
	return m.deleteBadgeErr
}
func (m *MockBadgeService) GetBadgeById(ctx context.Context, badgeId int64) (*domain.BadgeResponse, error) {
	if m.badgeErr != nil {
		return nil, m.badgeErr
	}
	if m.badgeResult != nil {
		return m.badgeResult, nil
	}
	return &domain.BadgeResponse{BadgeId: badgeId, BadgeCode: "TOP_CONTRIBUTOR", BadgeName: "Top Contributor"}, nil
}
func (m *MockBadgeService) ListBadges(ctx context.Context, isActive ...*bool) ([]domain.BadgeResponse, error) {
	return m.badgesResult, nil
}

func TestRouter_HealthEndpoint(t *testing.T) {
	router := handlers.SetupRouter(nil, nil, nil, nil, nil)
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
	router := handlers.SetupRouter(nil, nil, repMock, nil, nil)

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
	router := handlers.SetupRouter(nil, nil, repMock, nil, nil)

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
	router := handlers.SetupRouter(nil, nil, nil, badgeMock, nil)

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

func TestReputationHandler_AdminManagement(t *testing.T) {
	repMock := &MockReputationService{
		rulesResult: []domain.ReputationRuleResponse{
			{RuleId: 1, RuleCode: "UPVOTE", RuleName: "Upvote", PointsDelta: 10, IsActive: true},
			{RuleId: 2, RuleCode: "INACTIVE", RuleName: "Inactive", PointsDelta: 0, IsActive: false},
		},
		ruleResult: &domain.ReputationRuleResponse{
			RuleId: 1, RuleCode: "UPVOTE", RuleName: "Upvote", PointsDelta: 10, IsActive: true,
		},
	}
	router := handlers.SetupRouter(nil, nil, repMock, nil, nil)

	// 1. Create rule success (201)
	createBody, _ := json.Marshal(domain.CreateReputationRuleRequest{
		RuleCode:    "NEW_RULE",
		RuleName:    "New Rule",
		EventType:   "NEW",
		PointsDelta: 5,
	})
	reqCreate := httptest.NewRequest("POST", "/api/admin/reputation/rules", bytes.NewReader(createBody))
	reqCreate.Header.Set("Content-Type", "application/json")
	wCreate := httptest.NewRecorder()
	router.ServeHTTP(wCreate, reqCreate)
	if wCreate.Code != http.StatusCreated {
		t.Errorf("expected 201 Created, got %d", wCreate.Code)
	}

	// 2. Create rule duplicate (409 Conflict)
	repMock.createRuleErr = domain.ErrRuleAlreadyExists
	reqDup := httptest.NewRequest("POST", "/api/admin/reputation/rules", bytes.NewReader(createBody))
	wDup := httptest.NewRecorder()
	router.ServeHTTP(wDup, reqDup)
	if wDup.Code != http.StatusConflict {
		t.Errorf("expected 409 Conflict for duplicate rule, got %d", wDup.Code)
	}
	repMock.createRuleErr = nil

	// 3. Update rule success (200)
	updateBody, _ := json.Marshal(domain.UpdateReputationRuleRequest{
		RuleName:    "Updated Rule Name",
		EventType:   "UPVOTE",
		PointsDelta: 15,
	})
	reqUpdate := httptest.NewRequest("PUT", "/api/admin/reputation/rules/1", bytes.NewReader(updateBody))
	wUpdate := httptest.NewRecorder()
	router.ServeHTTP(wUpdate, reqUpdate)
	if wUpdate.Code != http.StatusOK {
		t.Errorf("expected 200 OK, got %d", wUpdate.Code)
	}

	// 4. Update rule not found (404)
	repMock.updateRuleErr = domain.ErrRuleNotFound
	reqUpdate404 := httptest.NewRequest("PUT", "/api/admin/reputation/rules/999", bytes.NewReader(updateBody))
	wUpdate404 := httptest.NewRecorder()
	router.ServeHTTP(wUpdate404, reqUpdate404)
	if wUpdate404.Code != http.StatusNotFound {
		t.Errorf("expected 404 Not Found, got %d", wUpdate404.Code)
	}
	repMock.updateRuleErr = nil

	// 5. Update rule invalid ID (400)
	reqUpdateBadId := httptest.NewRequest("PUT", "/api/admin/reputation/rules/invalid", bytes.NewReader(updateBody))
	wUpdateBadId := httptest.NewRecorder()
	router.ServeHTTP(wUpdateBadId, reqUpdateBadId)
	if wUpdateBadId.Code != http.StatusBadRequest {
		t.Errorf("expected 400 Bad Request, got %d", wUpdateBadId.Code)
	}

	// 6. List admin rules with ?is_active=true (200)
	reqListAdmin := httptest.NewRequest("GET", "/api/admin/reputation/rules?is_active=true", nil)
	wListAdmin := httptest.NewRecorder()
	router.ServeHTTP(wListAdmin, reqListAdmin)
	if wListAdmin.Code != http.StatusOK {
		t.Errorf("expected 200 OK, got %d", wListAdmin.Code)
	}

	// 7. Get admin rule detail (200)
	reqDetailAdmin := httptest.NewRequest("GET", "/api/admin/reputation/rules/1", nil)
	wDetailAdmin := httptest.NewRecorder()
	router.ServeHTTP(wDetailAdmin, reqDetailAdmin)
	if wDetailAdmin.Code != http.StatusOK {
		t.Errorf("expected 200 OK, got %d", wDetailAdmin.Code)
	}

	// 8. Get admin rule detail not found (404)
	repMock.ruleErr = domain.ErrRuleNotFound
	reqDetail404 := httptest.NewRequest("GET", "/api/admin/reputation/rules/999", nil)
	wDetail404 := httptest.NewRecorder()
	router.ServeHTTP(wDetail404, reqDetail404)
	if wDetail404.Code != http.StatusNotFound {
		t.Errorf("expected 404 Not Found, got %d", wDetail404.Code)
	}
}

func TestBadgeHandler_AdminManagement(t *testing.T) {
	badgeMock := &MockBadgeService{
		badgesResult: []domain.BadgeResponse{
			{BadgeId: 1, BadgeCode: "BRONZE", BadgeName: "Bronze", CriteriaType: "KARMA", CriteriaValue: 50, IsActive: true},
			{BadgeId: 2, BadgeCode: "INACTIVE", BadgeName: "Inactive", CriteriaType: "KARMA", CriteriaValue: 10, IsActive: false},
		},
		badgeResult: &domain.BadgeResponse{
			BadgeId: 1, BadgeCode: "BRONZE", BadgeName: "Bronze", CriteriaType: "KARMA", CriteriaValue: 50, IsActive: true,
		},
	}
	router := handlers.SetupRouter(nil, nil, nil, badgeMock, nil)

	// 1. Create badge success (201)
	createBody, _ := json.Marshal(domain.CreateBadgeRequest{
		BadgeCode:     "SILVER",
		BadgeName:     "Silver",
		CriteriaType:  "KARMA",
		CriteriaValue: 200,
	})
	reqCreate := httptest.NewRequest("POST", "/api/admin/badges", bytes.NewReader(createBody))
	reqCreate.Header.Set("Content-Type", "application/json")
	wCreate := httptest.NewRecorder()
	router.ServeHTTP(wCreate, reqCreate)
	if wCreate.Code != http.StatusCreated {
		t.Errorf("expected 201 Created, got %d", wCreate.Code)
	}

	// 2. Create badge duplicate (409 Conflict)
	badgeMock.createBadgeErr = domain.ErrBadgeAlreadyExists
	reqDup := httptest.NewRequest("POST", "/api/admin/badges", bytes.NewReader(createBody))
	wDup := httptest.NewRecorder()
	router.ServeHTTP(wDup, reqDup)
	if wDup.Code != http.StatusConflict {
		t.Errorf("expected 409 Conflict, got %d", wDup.Code)
	}
	badgeMock.createBadgeErr = nil

	// 3. Update badge success (200)
	updateBody, _ := json.Marshal(domain.UpdateBadgeRequest{
		BadgeName:     "Silver Updated",
		CriteriaType:  "KARMA",
		CriteriaValue: 250,
	})
	reqUpdate := httptest.NewRequest("PUT", "/api/admin/badges/1", bytes.NewReader(updateBody))
	wUpdate := httptest.NewRecorder()
	router.ServeHTTP(wUpdate, reqUpdate)
	if wUpdate.Code != http.StatusOK {
		t.Errorf("expected 200 OK, got %d", wUpdate.Code)
	}

	// 4. Update badge not found (404)
	badgeMock.updateBadgeErr = domain.ErrBadgeNotFound
	reqUpdate404 := httptest.NewRequest("PUT", "/api/admin/badges/999", bytes.NewReader(updateBody))
	wUpdate404 := httptest.NewRecorder()
	router.ServeHTTP(wUpdate404, reqUpdate404)
	if wUpdate404.Code != http.StatusNotFound {
		t.Errorf("expected 404 Not Found, got %d", wUpdate404.Code)
	}
	badgeMock.updateBadgeErr = nil

	// 5. Delete badge in use (409 Conflict)
	badgeMock.deleteBadgeErr = domain.ErrBadgeInUse
	reqDelConflict := httptest.NewRequest("DELETE", "/api/admin/badges/1", nil)
	wDelConflict := httptest.NewRecorder()
	router.ServeHTTP(wDelConflict, reqDelConflict)
	if wDelConflict.Code != http.StatusConflict {
		t.Errorf("expected 409 Conflict for badge in use, got %d", wDelConflict.Code)
	}

	// 6. Delete badge success (200)
	badgeMock.deleteBadgeErr = nil
	reqDelSuccess := httptest.NewRequest("DELETE", "/api/admin/badges/2", nil)
	wDelSuccess := httptest.NewRecorder()
	router.ServeHTTP(wDelSuccess, reqDelSuccess)
	if wDelSuccess.Code != http.StatusOK {
		t.Errorf("expected 200 OK for successful delete, got %d", wDelSuccess.Code)
	}

	// 7. Delete badge not found (404)
	badgeMock.deleteBadgeErr = domain.ErrBadgeNotFound
	reqDel404 := httptest.NewRequest("DELETE", "/api/admin/badges/999", nil)
	wDel404 := httptest.NewRecorder()
	router.ServeHTTP(wDel404, reqDel404)
	if wDel404.Code != http.StatusNotFound {
		t.Errorf("expected 404 Not Found, got %d", wDel404.Code)
	}
	badgeMock.deleteBadgeErr = nil

	// 8. List admin badges with ?is_active=false (200)
	reqListAdmin := httptest.NewRequest("GET", "/api/admin/badges?is_active=false", nil)
	wListAdmin := httptest.NewRecorder()
	router.ServeHTTP(wListAdmin, reqListAdmin)
	if wListAdmin.Code != http.StatusOK {
		t.Errorf("expected 200 OK, got %d", wListAdmin.Code)
	}

	// 9. Get badge detail success (200)
	reqDetail := httptest.NewRequest("GET", "/api/admin/badges/1", nil)
	wDetail := httptest.NewRecorder()
	router.ServeHTTP(wDetail, reqDetail)
	if wDetail.Code != http.StatusOK {
		t.Errorf("expected 200 OK, got %d", wDetail.Code)
	}

	// 10. Get badge detail not found (404)
	badgeMock.badgeErr = domain.ErrBadgeNotFound
	reqDetail404 := httptest.NewRequest("GET", "/api/admin/badges/999", nil)
	wDetail404 := httptest.NewRecorder()
	router.ServeHTTP(wDetail404, reqDetail404)
	if wDetail404.Code != http.StatusNotFound {
		t.Errorf("expected 404 Not Found, got %d", wDetail404.Code)
	}
	badgeMock.badgeErr = nil

	// 11. Public badges endpoint (200)
	reqPublic := httptest.NewRequest("GET", "/api/badges", nil)
	wPublic := httptest.NewRecorder()
	router.ServeHTTP(wPublic, reqPublic)
	if wPublic.Code != http.StatusOK {
		t.Errorf("expected 200 OK, got %d", wPublic.Code)
	}
}
