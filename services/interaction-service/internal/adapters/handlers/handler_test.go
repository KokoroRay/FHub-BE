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
func (m *MockReputationService) ListRules(ctx context.Context, params domain.ReputationRulesListParams) (*domain.PagedReputationRulesResult, error) {
	page := params.Page
	if page < 1 {
		page = 1
	}
	pageSize := params.PageSize
	if pageSize < 1 {
		pageSize = 20
	}
	return &domain.PagedReputationRulesResult{
		Data:     m.rulesResult,
		Total:    int64(len(m.rulesResult)),
		Page:     page,
		PageSize: pageSize,
	}, nil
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
func (m *MockBadgeService) ListBadges(ctx context.Context, params domain.BadgeListParams) (*domain.PagedBadgesResult, error) {
	page := params.Page
	if page < 1 {
		page = 1
	}
	pageSize := params.PageSize
	if pageSize < 1 {
		pageSize = 20
	}
	return &domain.PagedBadgesResult{
		Data:     m.badgesResult,
		Total:    int64(len(m.badgesResult)),
		Page:     page,
		PageSize: pageSize,
	}, nil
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

func TestReputationHandler_ListRules_QueryParams(t *testing.T) {
	repMock := &MockReputationService{
		rulesResult: []domain.ReputationRuleResponse{
			{RuleId: 1, RuleCode: "UPVOTE", RuleName: "Upvote", EventType: "VOTE", PointsDelta: 10, IsActive: true},
			{RuleId: 2, RuleCode: "DOWNVOTE", RuleName: "Downvote", EventType: "VOTE", PointsDelta: -5, IsActive: true},
		},
	}
	router := handlers.SetupRouter(nil, nil, repMock, nil, nil)

	tests := []struct {
		name           string
		url            string
		expectedStatus int
		checkBody      func(t *testing.T, body []byte)
	}{
		{
			name:           "NoParams_Returns200WithPagedResult",
			url:            "/api/admin/reputation/rules",
			expectedStatus: http.StatusOK,
			checkBody: func(t *testing.T, body []byte) {
				var result map[string]interface{}
				if err := json.Unmarshal(body, &result); err != nil {
					t.Fatalf("expected JSON object, got: %s", body)
				}
				if _, ok := result["data"]; !ok {
					t.Error("expected 'data' field in paged response")
				}
				if _, ok := result["total"]; !ok {
					t.Error("expected 'total' field in paged response")
				}
				if _, ok := result["page"]; !ok {
					t.Error("expected 'page' field in paged response")
				}
				if _, ok := result["page_size"]; !ok {
					t.Error("expected 'page_size' field in paged response")
				}
			},
		},
		{
			name:           "FilterIsActive_True_Returns200",
			url:            "/api/admin/reputation/rules?is_active=true",
			expectedStatus: http.StatusOK,
		},
		{
			name:           "FilterIsActive_False_Returns200",
			url:            "/api/admin/reputation/rules?is_active=false",
			expectedStatus: http.StatusOK,
		},
		{
			name:           "FilterIsActive_Invalid_Returns400",
			url:            "/api/admin/reputation/rules?is_active=maybe",
			expectedStatus: http.StatusBadRequest,
		},
		{
			name:           "FilterEventType_Returns200",
			url:            "/api/admin/reputation/rules?event_type=VOTE",
			expectedStatus: http.StatusOK,
		},
		{
			name:           "FilterKeyword_Returns200",
			url:            "/api/admin/reputation/rules?keyword=upvote",
			expectedStatus: http.StatusOK,
		},
		{
			name:           "Pagination_ValidPageAndSize_Returns200",
			url:            "/api/admin/reputation/rules?page=1&page_size=10",
			expectedStatus: http.StatusOK,
		},
		{
			name:           "Pagination_InvalidPage_Returns400",
			url:            "/api/admin/reputation/rules?page=abc",
			expectedStatus: http.StatusBadRequest,
		},
		{
			name:           "Pagination_NegativePageSize_Returns400",
			url:            "/api/admin/reputation/rules?page_size=-1",
			expectedStatus: http.StatusBadRequest,
		},
		{
			name:           "Sort_ByRuleCode_Returns200",
			url:            "/api/admin/reputation/rules?sort_by=rule_code&sort_dir=asc",
			expectedStatus: http.StatusOK,
		},
		{
			name:           "Sort_DescDir_Returns200",
			url:            "/api/admin/reputation/rules?sort_by=created_at&sort_dir=desc",
			expectedStatus: http.StatusOK,
		},
		{
			name:           "CombinedParams_Returns200",
			url:            "/api/admin/reputation/rules?is_active=true&event_type=VOTE&keyword=upvote&page=1&page_size=5&sort_by=rule_code&sort_dir=asc",
			expectedStatus: http.StatusOK,
		},
	}

	for _, tc := range tests {
		t.Run(tc.name, func(t *testing.T) {
			req := httptest.NewRequest("GET", tc.url, nil)
			w := httptest.NewRecorder()
			router.ServeHTTP(w, req)
			if w.Code != tc.expectedStatus {
				t.Errorf("expected %d, got %d — body: %s", tc.expectedStatus, w.Code, w.Body.String())
			}
			if tc.checkBody != nil && w.Code == http.StatusOK {
				tc.checkBody(t, w.Body.Bytes())
			}
		})
	}
}

func TestReputationHandler_GetRuleDetail(t *testing.T) {
	staffId := int64(10)
	repMock := &MockReputationService{
		ruleResult: &domain.ReputationRuleResponse{
			RuleId:           1,
			RuleCode:         "POST_UPVOTED",
			RuleName:         "Post Upvoted",
			EventType:        "VOTE",
			PointsDelta:      10,
			IsActive:         true,
			CreatedByStaffId: &staffId,
			UpdatedByStaffId: &staffId,
			CreatedAt:        time.Now(),
			UpdatedAt:        time.Now(),
		},
	}
	router := handlers.SetupRouter(nil, nil, repMock, nil, nil)

	t.Run("ValidID_Returns200WithFullFields", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/admin/reputation/rules/1", nil)
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusOK {
			t.Fatalf("expected 200, got %d", w.Code)
		}

		var resp domain.ReputationRuleResponse
		if err := json.Unmarshal(w.Body.Bytes(), &resp); err != nil {
			t.Fatalf("failed to decode response: %v", err)
		}
		if resp.RuleId != 1 || resp.RuleCode != "POST_UPVOTED" {
			t.Errorf("unexpected response content: %+v", resp)
		}
		if resp.CreatedByStaffId == nil || *resp.CreatedByStaffId != staffId {
			t.Errorf("expected CreatedByStaffId=%d, got %v", staffId, resp.CreatedByStaffId)
		}
	})

	t.Run("PublicRoute_ValidID_Returns200", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/reputation/rules/1", nil)
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusOK {
			t.Errorf("expected 200, got %d", w.Code)
		}
	})

	t.Run("InvalidID_NonNumeric_Returns400", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/admin/reputation/rules/abc", nil)
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400 for non-numeric ID, got %d", w.Code)
		}
	})

	t.Run("InvalidID_ZeroOrNegative_Returns400", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/admin/reputation/rules/0", nil)
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400 for 0 ID, got %d", w.Code)
		}
	})

	t.Run("NonExistentID_Returns404", func(t *testing.T) {
		repMock.ruleErr = domain.ErrRuleNotFound
		req := httptest.NewRequest("GET", "/api/admin/reputation/rules/999", nil)
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusNotFound {
			t.Errorf("expected 404 for not found, got %d", w.Code)
		}
		repMock.ruleErr = nil
	})
}

func TestReputationHandler_UpdateRule(t *testing.T) {
	repMock := &MockReputationService{}
	router := handlers.SetupRouter(nil, nil, repMock, nil, nil)

	t.Run("ValidUpdate_Returns200WithUpdatedRule", func(t *testing.T) {
		dailyLimit := 30
		activeVal := true
		payload := domain.UpdateReputationRuleRequest{
			RuleName:    "Updated Question Upvoted",
			PointsDelta: 20,
			DailyLimit:  &dailyLimit,
			IsActive:    &activeVal,
		}
		body, _ := json.Marshal(payload)
		req := httptest.NewRequest("PUT", "/api/admin/reputation/rules/5", bytes.NewReader(body))
		req.Header.Set("Content-Type", "application/json")
		req.Header.Set("X-User-Id", "900")
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)

		if w.Code != http.StatusOK {
			t.Fatalf("expected 200, got %d — body: %s", w.Code, w.Body.String())
		}
	})

	t.Run("InvalidID_Format_Returns400", func(t *testing.T) {
		body, _ := json.Marshal(domain.UpdateReputationRuleRequest{RuleName: "Valid Name"})
		req := httptest.NewRequest("PUT", "/api/admin/reputation/rules/not-an-id", bytes.NewReader(body))
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400 for bad id format, got %d", w.Code)
		}
	})

	t.Run("InvalidPayload_BadJSON_Returns400", func(t *testing.T) {
		req := httptest.NewRequest("PUT", "/api/admin/reputation/rules/1", bytes.NewReader([]byte("{invalid-json}")))
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400 for bad json payload, got %d", w.Code)
		}
	})

	t.Run("Validation_InvalidInputFromService_Returns400", func(t *testing.T) {
		repMock.updateRuleErr = domain.ErrInvalidInput
		body, _ := json.Marshal(domain.UpdateReputationRuleRequest{RuleName: ""})
		req := httptest.NewRequest("PUT", "/api/admin/reputation/rules/1", bytes.NewReader(body))
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400 for validation error, got %d", w.Code)
		}
		repMock.updateRuleErr = nil
	})

	t.Run("NotFoundFromService_Returns404", func(t *testing.T) {
		repMock.updateRuleErr = domain.ErrRuleNotFound
		body, _ := json.Marshal(domain.UpdateReputationRuleRequest{RuleName: "Valid Name"})
		req := httptest.NewRequest("PUT", "/api/admin/reputation/rules/9999", bytes.NewReader(body))
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusNotFound {
			t.Errorf("expected 404 for rule not found, got %d", w.Code)
		}
		repMock.updateRuleErr = nil
	})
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
	reqCreate.Header.Set("X-User-Id", "99")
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

	// 3. Update rule success (200) with X-User-Id header
	activeVal := false
	dailyLimit := 100
	desc := "Updated description"
	updateBody, _ := json.Marshal(domain.UpdateReputationRuleRequest{
		RuleName:    "Updated Rule Name",
		PointsDelta: 15,
		DailyLimit:  &dailyLimit,
		Description: &desc,
		IsActive:    &activeVal,
	})
	reqUpdate := httptest.NewRequest("PUT", "/api/admin/reputation/rules/1", bytes.NewReader(updateBody))
	reqUpdate.Header.Set("Content-Type", "application/json")
	reqUpdate.Header.Set("X-User-Id", "777")
	wUpdate := httptest.NewRecorder()
	router.ServeHTTP(wUpdate, reqUpdate)
	if wUpdate.Code != http.StatusOK {
		t.Errorf("expected 200 OK, got %d", wUpdate.Code)
	}

	// 3.5 Update rule public route success (200)
	reqUpdatePublic := httptest.NewRequest("PUT", "/api/reputation/rules/1", bytes.NewReader(updateBody))
	reqUpdatePublic.Header.Set("Content-Type", "application/json")
	wUpdatePublic := httptest.NewRecorder()
	router.ServeHTTP(wUpdatePublic, reqUpdatePublic)
	if wUpdatePublic.Code != http.StatusOK {
		t.Errorf("expected 200 OK for public route, got %d", wUpdatePublic.Code)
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

	// 5.5 Update rule invalid body (400)
	reqUpdateBadBody := httptest.NewRequest("PUT", "/api/admin/reputation/rules/1", bytes.NewReader([]byte("invalid json")))
	wUpdateBadBody := httptest.NewRecorder()
	router.ServeHTTP(wUpdateBadBody, reqUpdateBadBody)
	if wUpdateBadBody.Code != http.StatusBadRequest {
		t.Errorf("expected 400 Bad Request for bad JSON, got %d", wUpdateBadBody.Code)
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

	// 1. Create badge success (201) with header
	createBody, _ := json.Marshal(domain.CreateBadgeRequest{
		BadgeCode:     "SILVER",
		BadgeName:     "Silver",
		CriteriaType:  "KARMA_THRESHOLD",
		CriteriaValue: 200,
	})
	reqCreate := httptest.NewRequest("POST", "/api/admin/badges", bytes.NewReader(createBody))
	reqCreate.Header.Set("Content-Type", "application/json")
	reqCreate.Header.Set("X-User-Id", "888")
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

	// 3. Update badge success (200) with header
	updateBody, _ := json.Marshal(domain.UpdateBadgeRequest{
		BadgeName:     "Silver Updated",
		CriteriaType:  "KARMA_THRESHOLD",
		CriteriaValue: 250,
	})
	reqUpdate := httptest.NewRequest("PUT", "/api/admin/badges/1", bytes.NewReader(updateBody))
	reqUpdate.Header.Set("Content-Type", "application/json")
	reqUpdate.Header.Set("X-User-Id", "999")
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

func TestBadgeHandler_CreateUpdateDelete_Endpoints(t *testing.T) {
	badgeMock := &MockBadgeService{}
	router := handlers.SetupRouter(nil, nil, nil, badgeMock, nil)

	t.Run("CreateBadge_BadJSON_Returns400", func(t *testing.T) {
		req := httptest.NewRequest("POST", "/api/admin/badges", bytes.NewReader([]byte("invalid json")))
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400, got %d", w.Code)
		}
	})

	t.Run("CreateBadge_PublicRoute_Returns201", func(t *testing.T) {
		body, _ := json.Marshal(domain.CreateBadgeRequest{
			BadgeCode:     "PUBLIC_BADGE",
			BadgeName:     "Public Badge",
			CriteriaType:  "KARMA_THRESHOLD",
			CriteriaValue: 50,
		})
		req := httptest.NewRequest("POST", "/api/badges", bytes.NewReader(body))
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusCreated {
			t.Errorf("expected 201, got %d", w.Code)
		}
	})

	t.Run("UpdateBadge_InvalidID_Returns400", func(t *testing.T) {
		body, _ := json.Marshal(domain.UpdateBadgeRequest{BadgeName: "Name"})
		req := httptest.NewRequest("PUT", "/api/admin/badges/invalid", bytes.NewReader(body))
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400, got %d", w.Code)
		}
	})

	t.Run("UpdateBadge_BadJSON_Returns400", func(t *testing.T) {
		req := httptest.NewRequest("PUT", "/api/admin/badges/1", bytes.NewReader([]byte("bad json")))
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400, got %d", w.Code)
		}
	})

	t.Run("UpdateBadge_PublicRoute_Returns200", func(t *testing.T) {
		body, _ := json.Marshal(domain.UpdateBadgeRequest{
			BadgeName:     "Updated Public Badge",
			CriteriaType:  "KARMA_THRESHOLD",
			CriteriaValue: 100,
		})
		req := httptest.NewRequest("PUT", "/api/badges/1", bytes.NewReader(body))
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusOK {
			t.Errorf("expected 200, got %d", w.Code)
		}
	})

	t.Run("DeleteBadge_InvalidID_Returns400", func(t *testing.T) {
		req := httptest.NewRequest("DELETE", "/api/admin/badges/bad-id", nil)
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400, got %d", w.Code)
		}
	})

	t.Run("DeleteBadge_PublicRoute_Returns200", func(t *testing.T) {
		req := httptest.NewRequest("DELETE", "/api/badges/2", nil)
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusOK {
			t.Errorf("expected 200, got %d", w.Code)
		}
	})
}

func TestBadgeHandler_ListBadges_QueryParams(t *testing.T) {
	badgeMock := &MockBadgeService{
		badgesResult: []domain.BadgeResponse{
			{BadgeId: 1, BadgeCode: "BRONZE", BadgeName: "Bronze Contributor", CriteriaType: "KARMA_THRESHOLD", CriteriaValue: 50, IsActive: true},
			{BadgeId: 2, BadgeCode: "SILVER", BadgeName: "Silver Contributor", CriteriaType: "KARMA_THRESHOLD", CriteriaValue: 200, IsActive: true},
		},
	}
	router := handlers.SetupRouter(nil, nil, nil, badgeMock, nil)

	tests := []struct {
		name           string
		url            string
		expectedStatus int
		checkBody      func(t *testing.T, body []byte)
	}{
		{
			name:           "NoParams_Returns200WithPagedResult",
			url:            "/api/admin/badges",
			expectedStatus: http.StatusOK,
			checkBody: func(t *testing.T, body []byte) {
				var result map[string]interface{}
				if err := json.Unmarshal(body, &result); err != nil {
					t.Fatalf("expected JSON object, got: %s", body)
				}
				if _, ok := result["data"]; !ok {
					t.Error("expected 'data' in response")
				}
				if _, ok := result["total"]; !ok {
					t.Error("expected 'total' in response")
				}
				if _, ok := result["page"]; !ok {
					t.Error("expected 'page' in response")
				}
				if _, ok := result["page_size"]; !ok {
					t.Error("expected 'page_size' in response")
				}
			},
		},
		{
			name:           "FilterIsActive_True_Returns200",
			url:            "/api/admin/badges?is_active=true",
			expectedStatus: http.StatusOK,
		},
		{
			name:           "FilterIsActive_False_Returns200",
			url:            "/api/admin/badges?is_active=false",
			expectedStatus: http.StatusOK,
		},
		{
			name:           "FilterIsActive_Invalid_Returns400",
			url:            "/api/admin/badges?is_active=invalid_bool",
			expectedStatus: http.StatusBadRequest,
		},
		{
			name:           "FilterCriteriaType_Returns200",
			url:            "/api/admin/badges?criteria_type=KARMA_THRESHOLD",
			expectedStatus: http.StatusOK,
		},
		{
			name:           "FilterKeyword_Returns200",
			url:            "/api/admin/badges?keyword=contributor",
			expectedStatus: http.StatusOK,
		},
		{
			name:           "Pagination_ValidPageAndSize_Returns200",
			url:            "/api/admin/badges?page=1&page_size=10",
			expectedStatus: http.StatusOK,
		},
		{
			name:           "Pagination_InvalidPage_Returns400",
			url:            "/api/admin/badges?page=-1",
			expectedStatus: http.StatusBadRequest,
		},
		{
			name:           "Pagination_InvalidPageSize_Returns400",
			url:            "/api/admin/badges?page_size=abc",
			expectedStatus: http.StatusBadRequest,
		},
		{
			name:           "Sort_ByCriteriaValue_Desc_Returns200",
			url:            "/api/admin/badges?sort_by=criteria_value&sort_dir=desc",
			expectedStatus: http.StatusOK,
		},
		{
			name:           "CombinedParams_Returns200",
			url:            "/api/admin/badges?is_active=true&criteria_type=KARMA_THRESHOLD&keyword=contributor&page=1&page_size=5&sort_by=badge_code&sort_dir=asc",
			expectedStatus: http.StatusOK,
		},
	}

	for _, tc := range tests {
		t.Run(tc.name, func(t *testing.T) {
			req := httptest.NewRequest("GET", tc.url, nil)
			w := httptest.NewRecorder()
			router.ServeHTTP(w, req)
			if w.Code != tc.expectedStatus {
				t.Errorf("expected %d, got %d — body: %s", tc.expectedStatus, w.Code, w.Body.String())
			}
			if tc.checkBody != nil && w.Code == http.StatusOK {
				tc.checkBody(t, w.Body.Bytes())
			}
		})
	}
}

func TestBadgeHandler_GetBadgeDetail(t *testing.T) {
	staffId := int64(100)
	badgeMock := &MockBadgeService{
		badgeResult: &domain.BadgeResponse{
			BadgeId:          1,
			BadgeCode:        "TOP_CONTRIBUTOR",
			BadgeName:        "Top Contributor",
			CriteriaType:     "KARMA_THRESHOLD",
			CriteriaValue:    100,
			IsActive:         true,
			CreatedByStaffId: &staffId,
			UpdatedByStaffId: &staffId,
			CreatedAt:        time.Now(),
			UpdatedAt:        time.Now(),
		},
	}
	router := handlers.SetupRouter(nil, nil, nil, badgeMock, nil)

	t.Run("ValidID_Returns200WithFullDetail", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/admin/badges/1", nil)
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusOK {
			t.Fatalf("expected 200, got %d", w.Code)
		}

		var resp domain.BadgeResponse
		if err := json.Unmarshal(w.Body.Bytes(), &resp); err != nil {
			t.Fatalf("failed to decode response: %v", err)
		}
		if resp.BadgeId != 1 || resp.BadgeCode != "TOP_CONTRIBUTOR" {
			t.Errorf("unexpected badge response: %+v", resp)
		}
		if resp.CreatedByStaffId == nil || *resp.CreatedByStaffId != staffId {
			t.Errorf("expected CreatedByStaffId=%d, got %v", staffId, resp.CreatedByStaffId)
		}
	})

	t.Run("PublicRoute_ValidID_Returns200", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/badges/1", nil)
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusOK {
			t.Errorf("expected 200, got %d", w.Code)
		}
	})

	t.Run("InvalidID_NonNumeric_Returns400", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/admin/badges/invalid-id", nil)
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400 for non-numeric ID, got %d", w.Code)
		}
	})

	t.Run("InvalidID_ZeroOrNegative_Returns400", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/admin/badges/0", nil)
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400 for 0 ID, got %d", w.Code)
		}
	})

	t.Run("NonExistentID_Returns404", func(t *testing.T) {
		badgeMock.badgeErr = domain.ErrBadgeNotFound
		req := httptest.NewRequest("GET", "/api/admin/badges/999", nil)
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)
		if w.Code != http.StatusNotFound {
			t.Errorf("expected 404 for not found, got %d", w.Code)
		}
		badgeMock.badgeErr = nil
	})
}

// ----------------------------------------------------------------------------
// UC09: Reputation Rules for Student (UC9.1 & UC9.2) Tests
// ----------------------------------------------------------------------------

func intPtr(i int) *int { return &i }
func strPtr(s string) *string { return &s }

func TestStudent_UC09_ReputationRules(t *testing.T) {
	repMock := &MockReputationService{
		rulesResult: []domain.ReputationRuleResponse{
			{
				RuleId:      1,
				RuleCode:    "QUESTION_CREATED",
				RuleName:    "Đặt câu hỏi học thuật mới",
				EventType:   "QUESTION_CREATE",
				PointsDelta: 2,
				DailyLimit:  intPtr(10),
				Description: strPtr("Thưởng điểm khi sinh viên đặt câu hỏi mới hợp lệ trên diễn đàn."),
				IsActive:    true,
			},
			{
				RuleId:      2,
				RuleCode:    "QUESTION_UPVOTED",
				RuleName:    "Câu hỏi nhận được Upvote",
				EventType:   "QUESTION_UPVOTE",
				PointsDelta: 5,
				DailyLimit:  intPtr(50),
				Description: strPtr("Thưởng điểm cho tác giả khi câu hỏi được thành viên khác đánh giá hữu ích."),
				IsActive:    true,
			},
			{
				RuleId:      3,
				RuleCode:    "CONTENT_VIOLATION_PENALTY",
				RuleName:    "Vi phạm quy tắc cộng đồng",
				EventType:   "GOVERNANCE_PENALTY",
				PointsDelta: -20,
				DailyLimit:  nil,
				Description: strPtr("Trừ điểm uy tín khi nội dung bị gỡ bỏ do vi phạm tiêu chuẩn cộng đồng FHub."),
				IsActive:    true,
			},
		},
		ruleResult: &domain.ReputationRuleResponse{
			RuleId:      2,
			RuleCode:    "QUESTION_UPVOTED",
			RuleName:    "Câu hỏi nhận được Upvote",
			EventType:   "QUESTION_UPVOTE",
			PointsDelta: 5,
			DailyLimit:  intPtr(50),
			Description: strPtr("Thưởng điểm cho tác giả khi câu hỏi được thành viên khác đánh giá hữu ích."),
			IsActive:    true,
		},
	}
	router := handlers.SetupRouter(nil, nil, repMock, nil, nil)

	// 1. UC9.1: View Reputation Rules List - Standard 200 OK
	t.Run("UC9.1_ListRules_Success_200", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/reputation/rules", nil)
		req.Header.Set("X-User-Role", "Student")
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)

		if w.Code != http.StatusOK {
			t.Fatalf("expected 200 OK, got %d", w.Code)
		}

		var pagedResp domain.PagedReputationRulesResult
		if err := json.Unmarshal(w.Body.Bytes(), &pagedResp); err != nil {
			t.Fatalf("failed to decode response: %v", err)
		}
		if len(pagedResp.Data) != 3 {
			t.Errorf("expected 3 rules, got %d", len(pagedResp.Data))
		}
		if pagedResp.Data[0].RuleCode != "QUESTION_CREATED" {
			t.Errorf("unexpected first rule code: %s", pagedResp.Data[0].RuleCode)
		}
	})

	// 2. UC9.1: Filter by event_type
	t.Run("UC9.1_ListRules_FilterEventType_200", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/reputation/rules?event_type=QUESTION_UPVOTE", nil)
		req.Header.Set("X-User-Role", "Student")
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)

		if w.Code != http.StatusOK {
			t.Errorf("expected 200 OK, got %d", w.Code)
		}
	})

	// 3. UC9.1: Search by search/keyword
	t.Run("UC9.1_ListRules_SearchKeyword_200", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/reputation/rules?search=Upvote", nil)
		req.Header.Set("X-User-Role", "Student")
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)

		if w.Code != http.StatusOK {
			t.Errorf("expected 200 OK, got %d", w.Code)
		}
	})

	// 4. UC9.1: Alias route /api/interactions/rules
	t.Run("UC9.1_ListRules_AliasRoute_200", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/interactions/rules", nil)
		req.Header.Set("X-User-Role", "Student")
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)

		if w.Code != http.StatusOK {
			t.Errorf("expected 200 OK for alias route, got %d", w.Code)
		}
	})

	// 5. UC9.1: Invalid pagination returns 400
	t.Run("UC9.1_ListRules_InvalidPage_Returns400", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/reputation/rules?page=invalid", nil)
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)

		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400 for invalid page param, got %d", w.Code)
		}
	})

	// 6. UC9.2: View Rule Detail - Standard 200 OK
	t.Run("UC9.2_GetRuleDetail_Success_200", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/reputation/rules/2", nil)
		req.Header.Set("X-User-Role", "Student")
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)

		if w.Code != http.StatusOK {
			t.Fatalf("expected 200 OK, got %d", w.Code)
		}

		var resp domain.ReputationRuleResponse
		if err := json.Unmarshal(w.Body.Bytes(), &resp); err != nil {
			t.Fatalf("failed to decode response: %v", err)
		}
		if resp.RuleId != 2 || resp.RuleCode != "QUESTION_UPVOTED" {
			t.Errorf("unexpected rule response: %+v", resp)
		}
		if resp.PointsDelta != 5 {
			t.Errorf("expected PointsDelta=5, got %d", resp.PointsDelta)
		}
		if resp.DailyLimit == nil || *resp.DailyLimit != 50 {
			t.Errorf("expected DailyLimit=50, got %v", resp.DailyLimit)
		}
	})

	// 7. UC9.2: Rule Detail Alias Route
	t.Run("UC9.2_GetRuleDetail_AliasRoute_200", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/interactions/rules/2", nil)
		req.Header.Set("X-User-Role", "Student")
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)

		if w.Code != http.StatusOK {
			t.Errorf("expected 200 OK for alias route, got %d", w.Code)
		}
	})

	// 8. UC9.2: Non-numeric ID returns 400 Bad Request
	t.Run("UC9.2_GetRuleDetail_NonNumericID_Returns400", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/reputation/rules/invalid_code", nil)
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)

		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400 for non-numeric ID, got %d", w.Code)
		}
	})

	// 9. UC9.2: Negative or Zero ID returns 400 Bad Request
	t.Run("UC9.2_GetRuleDetail_ZeroOrNegativeID_Returns400", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/reputation/rules/-5", nil)
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)

		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400 for negative ID, got %d", w.Code)
		}
	})

	// 10. UC9.2: Non-existent ID returns 404 Not Found
	t.Run("UC9.2_GetRuleDetail_NotFound_Returns404", func(t *testing.T) {
		repMock.ruleErr = domain.ErrRuleNotFound
		req := httptest.NewRequest("GET", "/api/reputation/rules/99999", nil)
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)

		if w.Code != http.StatusNotFound {
			t.Errorf("expected 404 for non-existent rule, got %d", w.Code)
		}
		repMock.ruleErr = nil
	})

	// 11. Security: Student role attempting Create returns 403 Forbidden
	t.Run("Security_Student_CreateRule_Returns403Forbidden", func(t *testing.T) {
		payload := domain.CreateReputationRuleRequest{
			RuleCode:    "STUDENT_HACK",
			RuleName:    "Student Created Rule",
			EventType:   "CUSTOM",
			PointsDelta: 100,
		}
		bodyBytes, _ := json.Marshal(payload)
		req := httptest.NewRequest("POST", "/api/reputation/rules", bytes.NewReader(bodyBytes))
		req.Header.Set("Content-Type", "application/json")
		req.Header.Set("X-User-Role", "Student")
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)

		if w.Code != http.StatusForbidden {
			t.Errorf("expected 403 Forbidden for Student CreateRule, got %d", w.Code)
		}
	})

	// 12. Security: Student role attempting Update returns 403 Forbidden
	t.Run("Security_Student_UpdateRule_Returns403Forbidden", func(t *testing.T) {
		payload := domain.UpdateReputationRuleRequest{
			RuleName:    "Student Updated Rule",
			PointsDelta: 100,
		}
		bodyBytes, _ := json.Marshal(payload)
		req := httptest.NewRequest("PUT", "/api/reputation/rules/1", bytes.NewReader(bodyBytes))
		req.Header.Set("Content-Type", "application/json")
		req.Header.Set("X-User-Role", "Student")
		w := httptest.NewRecorder()
		router.ServeHTTP(w, req)

		if w.Code != http.StatusForbidden {
			t.Errorf("expected 403 Forbidden for Student UpdateRule, got %d", w.Code)
		}
	})
}


