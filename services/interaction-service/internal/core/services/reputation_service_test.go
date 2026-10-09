package services_test

import (
	"context"
	"strings"
	"testing"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"github.com/fhub/interaction-service/internal/core/services"
)

// MockReputationRuleRepo
type MockReputationRuleRepo struct {
	rulesByCode map[string]*domain.ReputationRule
	rulesById   map[int64]*domain.ReputationRule
	allRules    []domain.ReputationRule
	createErr   error
	updateErr   error
}

func (m *MockReputationRuleRepo) GetById(ctx context.Context, id int64) (*domain.ReputationRule, error) {
	if r, ok := m.rulesById[id]; ok {
		return r, nil
	}
	return nil, nil
}

func (m *MockReputationRuleRepo) GetByCode(ctx context.Context, code string) (*domain.ReputationRule, error) {
	if r, ok := m.rulesByCode[code]; ok {
		return r, nil
	}
	return nil, nil
}

func (m *MockReputationRuleRepo) List(ctx context.Context, params domain.ReputationRulesListParams) ([]domain.ReputationRule, int64, error) {
	var result []domain.ReputationRule
	for _, r := range m.allRules {
		if params.IsActive != nil && r.IsActive != *params.IsActive {
			continue
		}
		if params.EventType != "" && r.EventType != params.EventType {
			continue
		}
		if params.Keyword != "" {
			kw := strings.ToLower(params.Keyword)
			if !strings.Contains(strings.ToLower(r.RuleCode), kw) &&
				!strings.Contains(strings.ToLower(r.RuleName), kw) {
				continue
			}
		}
		result = append(result, r)
	}
	total := int64(len(result))
	// Apply pagination in mock
	page := params.Page
	if page < 1 {
		page = 1
	}
	pageSize := params.PageSize
	if pageSize < 1 {
		pageSize = 20
	}
	start := (page - 1) * pageSize
	if start > len(result) {
		return []domain.ReputationRule{}, total, nil
	}
	end := start + pageSize
	if end > len(result) {
		end = len(result)
	}
	return result[start:end], total, nil
}

func (m *MockReputationRuleRepo) ListActive(ctx context.Context) ([]domain.ReputationRule, error) {
	active := true
	rules, _, err := m.List(ctx, domain.ReputationRulesListParams{IsActive: &active})
	return rules, err
}

func (m *MockReputationRuleRepo) Create(ctx context.Context, rule *domain.ReputationRule) error {
	if m.createErr != nil {
		return m.createErr
	}
	if rule.ReputationRuleId <= 0 {
		rule.ReputationRuleId = int64(len(m.allRules) + 1)
	}
	m.allRules = append(m.allRules, *rule)
	m.rulesByCode[rule.RuleCode] = rule
	m.rulesById[rule.ReputationRuleId] = rule
	return nil
}

func (m *MockReputationRuleRepo) Update(ctx context.Context, rule *domain.ReputationRule) error {
	if m.updateErr != nil {
		return m.updateErr
	}
	m.rulesByCode[rule.RuleCode] = rule
	m.rulesById[rule.ReputationRuleId] = rule
	for i, r := range m.allRules {
		if r.ReputationRuleId == rule.ReputationRuleId {
			m.allRules[i] = *rule
			break
		}
	}
	return nil
}

// MockReputationTransactionRepo
type MockReputationTransactionRepo struct {
	transactions     []domain.ReputationTransaction
	todayPoints      int
	todayPointsErr   error
	duplicateVote    bool
	duplicateVoteErr error
	duplicateSource  bool
	createErr        error
}

func (m *MockReputationTransactionRepo) Create(ctx context.Context, tx *domain.ReputationTransaction) error {
	if m.createErr != nil {
		return m.createErr
	}
	tx.ReputationTransactionId = int64(len(m.transactions) + 1)
	m.transactions = append(m.transactions, *tx)
	return nil
}

func (m *MockReputationTransactionRepo) GetTodayPointsByRule(ctx context.Context, accountId int64, ruleId int64, startOfDay time.Time) (int, error) {
	return m.todayPoints, m.todayPointsErr
}

func (m *MockReputationTransactionRepo) CheckDuplicateVote(ctx context.Context, voteId int64) (bool, error) {
	return m.duplicateVote, m.duplicateVoteErr
}

func (m *MockReputationTransactionRepo) CheckDuplicateSource(ctx context.Context, accountId int64, ruleId int64, sourceType string, sourceId int64) (bool, error) {
	return m.duplicateSource, nil
}

func (m *MockReputationTransactionRepo) ListByAccountId(ctx context.Context, accountId int64, limit int, offset int) ([]domain.ReputationTransaction, int64, error) {
	return m.transactions, int64(len(m.transactions)), nil
}

// MockRepAccountRepo
type MockRepAccountRepo struct {
	accountsByUserId map[int64]*domain.EngagementAccount
	accountsById     map[int64]*domain.EngagementAccount
	createErr        error
}

func (m *MockRepAccountRepo) GetByUserId(ctx context.Context, userId int64) (*domain.EngagementAccount, error) {
	if a, ok := m.accountsByUserId[userId]; ok {
		return a, nil
	}
	return nil, nil
}

func (m *MockRepAccountRepo) GetById(ctx context.Context, accountId int64) (*domain.EngagementAccount, error) {
	if a, ok := m.accountsById[accountId]; ok {
		return a, nil
	}
	return nil, nil
}

func (m *MockRepAccountRepo) Create(ctx context.Context, account *domain.EngagementAccount) error {
	if m.createErr != nil {
		return m.createErr
	}
	account.EngagementAccountId = int64(len(m.accountsById) + 1)
	m.accountsByUserId[account.UserId] = account
	m.accountsById[account.EngagementAccountId] = account
	return nil
}

func (m *MockRepAccountRepo) Update(ctx context.Context, account *domain.EngagementAccount) error {
	m.accountsByUserId[account.UserId] = account
	m.accountsById[account.EngagementAccountId] = account
	return nil
}

func (m *MockRepAccountRepo) UpdateScore(ctx context.Context, accountId int64, delta int) (*domain.EngagementAccount, error) {
	a, ok := m.accountsById[accountId]
	if !ok {
		return nil, domain.ErrNotFound
	}
	a.ReputationScore += delta
	return a, nil
}

// MockEventBus
type MockEventBus struct {
	publishedReputation []domain.ProcessReputationEventRequest
	publishedBadgeEvals []int64
}

func (m *MockEventBus) PublishReputationEvent(ctx context.Context, event domain.ProcessReputationEventRequest) error {
	m.publishedReputation = append(m.publishedReputation, event)
	return nil
}

func (m *MockEventBus) PublishBadgeEvaluation(ctx context.Context, userId int64) error {
	m.publishedBadgeEvals = append(m.publishedBadgeEvals, userId)
	return nil
}

func (m *MockEventBus) SubscribeReputationEvents() <-chan domain.ProcessReputationEventRequest {
	return nil
}

func (m *MockEventBus) SubscribeBadgeEvaluations() <-chan int64 {
	return nil
}

func (m *MockEventBus) Close() {}

func setupReputationTest() (
	*MockReputationRuleRepo,
	*MockReputationTransactionRepo,
	*MockRepAccountRepo,
	*MockEventBus,
	ports.IReputationService,
) {
	ruleRepo := &MockReputationRuleRepo{
		rulesByCode: make(map[string]*domain.ReputationRule),
		rulesById:   make(map[int64]*domain.ReputationRule),
	}
	txRepo := &MockReputationTransactionRepo{}
	accountRepo := &MockRepAccountRepo{
		accountsByUserId: make(map[int64]*domain.EngagementAccount),
		accountsById:     make(map[int64]*domain.EngagementAccount),
	}
	bus := &MockEventBus{}

	// Seed default rule
	upvoteLimit := 50
	upvoteRule := &domain.ReputationRule{
		ReputationRuleId: 1,
		RuleCode:         "POST_UPVOTED",
		RuleName:         "Post Received Upvote",
		EventType:        "UPVOTE",
		PointsDelta:      10,
		DailyLimit:       &upvoteLimit,
		IsActive:         true,
	}
	ruleRepo.rulesByCode[upvoteRule.RuleCode] = upvoteRule
	ruleRepo.rulesById[upvoteRule.ReputationRuleId] = upvoteRule
	ruleRepo.allRules = append(ruleRepo.allRules, *upvoteRule)

	// Seed inactive rule
	inactiveRule := &domain.ReputationRule{
		ReputationRuleId: 2,
		RuleCode:         "LEGACY_RULE",
		RuleName:         "Legacy Rule",
		EventType:        "LEGACY",
		PointsDelta:      5,
		IsActive:         false,
	}
	ruleRepo.rulesByCode[inactiveRule.RuleCode] = inactiveRule
	ruleRepo.rulesById[inactiveRule.ReputationRuleId] = inactiveRule
	ruleRepo.allRules = append(ruleRepo.allRules, *inactiveRule)

	service := services.NewReputationService(ruleRepo, txRepo, accountRepo, nil, bus)
	return ruleRepo, txRepo, accountRepo, bus, service
}

func TestProcessEvent_Success(t *testing.T) {
	_, txRepo, accountRepo, bus, service := setupReputationTest()
	ctx := context.Background()

	voteId := int64(101)
	req := domain.ProcessReputationEventRequest{
		UserId:   1,
		RuleCode: "POST_UPVOTED",
		VoteId:   &voteId,
	}

	resp, err := service.ProcessEvent(ctx, req)
	if err != nil {
		t.Fatalf("expected success, got error: %v", err)
	}

	if resp.PointsDelta != 10 {
		t.Errorf("expected 10 points delta, got %d", resp.PointsDelta)
	}
	if resp.NewReputation != 10 {
		t.Errorf("expected 10 new karma, got %d", resp.NewReputation)
	}
	if len(txRepo.transactions) != 1 {
		t.Fatalf("expected 1 recorded transaction, got %d", len(txRepo.transactions))
	}
	if *txRepo.transactions[0].VoteId != 101 {
		t.Errorf("expected voteId 101, got %v", txRepo.transactions[0].VoteId)
	}
	if len(bus.publishedBadgeEvals) != 1 || bus.publishedBadgeEvals[0] != 1 {
		t.Errorf("expected badge evaluation triggered for user 1")
	}

	acc, _ := accountRepo.GetByUserId(ctx, 1)
	if acc.ReputationScore != 10 {
		t.Errorf("expected account score 10, got %d", acc.ReputationScore)
	}
}

func TestProcessEvent_WithOverrideAndDescription(t *testing.T) {
	_, txRepo, _, _, service := setupReputationTest()
	ctx := context.Background()

	overrideDelta := -15
	customDesc := "Penalty for spamming comments"
	req := domain.ProcessReputationEventRequest{
		UserId:              2,
		RuleCode:            "POST_UPVOTED",
		PointsDeltaOverride: &overrideDelta,
		Description:         &customDesc,
	}

	resp, err := service.ProcessEvent(ctx, req)
	if err != nil {
		t.Fatalf("expected success, got %v", err)
	}
	if resp.PointsDelta != -15 || resp.NewReputation != -15 {
		t.Errorf("expected -15 points, got %d, new: %d", resp.PointsDelta, resp.NewReputation)
	}
	if *txRepo.transactions[0].Description != customDesc {
		t.Errorf("expected custom description, got %s", *txRepo.transactions[0].Description)
	}
}

func TestProcessEvent_InvalidInput(t *testing.T) {
	_, _, _, _, service := setupReputationTest()
	ctx := context.Background()

	// Invalid userId
	_, err := service.ProcessEvent(ctx, domain.ProcessReputationEventRequest{
		UserId:   0,
		RuleCode: "POST_UPVOTED",
	})
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput, got %v", err)
	}

	// Empty rule code
	_, err = service.ProcessEvent(ctx, domain.ProcessReputationEventRequest{
		UserId:   1,
		RuleCode: "",
	})
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput, got %v", err)
	}
}

func TestProcessEvent_RuleNotFoundOrInactive(t *testing.T) {
	_, _, _, _, service := setupReputationTest()
	ctx := context.Background()

	// Rule not found
	_, err := service.ProcessEvent(ctx, domain.ProcessReputationEventRequest{
		UserId:   1,
		RuleCode: "NON_EXISTING",
	})
	if err != domain.ErrRuleNotFound {
		t.Errorf("expected ErrRuleNotFound, got %v", err)
	}

	// Inactive rule
	_, err = service.ProcessEvent(ctx, domain.ProcessReputationEventRequest{
		UserId:   1,
		RuleCode: "LEGACY_RULE",
	})
	if err != domain.ErrRuleInactive {
		t.Errorf("expected ErrRuleInactive, got %v", err)
	}
}

func TestProcessEvent_AccountDeactivated(t *testing.T) {
	_, _, accountRepo, _, service := setupReputationTest()
	ctx := context.Background()

	// Seed deactivated account
	accountRepo.accountsByUserId[99] = &domain.EngagementAccount{
		EngagementAccountId: 99,
		UserId:              99,
		ReputationScore:     50,
		IsActive:            false,
	}
	accountRepo.accountsById[99] = accountRepo.accountsByUserId[99]

	_, err := service.ProcessEvent(ctx, domain.ProcessReputationEventRequest{
		UserId:   99,
		RuleCode: "POST_UPVOTED",
	})
	if err != domain.ErrAccountDeactivated {
		t.Errorf("expected ErrAccountDeactivated, got %v", err)
	}
}

func TestProcessEvent_DuplicateVote(t *testing.T) {
	_, txRepo, _, _, service := setupReputationTest()
	ctx := context.Background()

	txRepo.duplicateVote = true
	voteId := int64(999)

	_, err := service.ProcessEvent(ctx, domain.ProcessReputationEventRequest{
		UserId:   1,
		RuleCode: "POST_UPVOTED",
		VoteId:   &voteId,
	})
	if err != domain.ErrDuplicateEvent {
		t.Errorf("expected ErrDuplicateEvent, got %v", err)
	}
}

func TestProcessEvent_DuplicateSource(t *testing.T) {
	_, txRepo, _, _, service := setupReputationTest()
	ctx := context.Background()

	txRepo.duplicateSource = true
	srcType := "Article"
	srcId := int64(123)

	_, err := service.ProcessEvent(ctx, domain.ProcessReputationEventRequest{
		UserId:     1,
		RuleCode:   "POST_UPVOTED",
		SourceType: &srcType,
		SourceId:   &srcId,
	})
	if err != domain.ErrDuplicateEvent {
		t.Errorf("expected ErrDuplicateEvent, got %v", err)
	}
}

func TestProcessEvent_DailyLimitCapping(t *testing.T) {
	_, txRepo, _, _, service := setupReputationTest()
	ctx := context.Background()

	// Today earned 45 points, daily limit is 50, delta is 10
	// Effective delta should be capped to 5!
	txRepo.todayPoints = 45

	resp, err := service.ProcessEvent(ctx, domain.ProcessReputationEventRequest{
		UserId:   1,
		RuleCode: "POST_UPVOTED",
	})
	if err != nil {
		t.Fatalf("expected success with capped points, got error: %v", err)
	}
	if resp.PointsDelta != 5 {
		t.Errorf("expected points delta capped to 5, got %d", resp.PointsDelta)
	}

	// If already reached limit 50 -> ErrDailyLimitExceeded
	txRepo.todayPoints = 50
	_, err = service.ProcessEvent(ctx, domain.ProcessReputationEventRequest{
		UserId:   1,
		RuleCode: "POST_UPVOTED",
	})
	if err != domain.ErrDailyLimitExceeded {
		t.Errorf("expected ErrDailyLimitExceeded, got %v", err)
	}
}

func TestUC29_ViewRulesAndDetail(t *testing.T) {
	_, _, _, _, service := setupReputationTest()
	ctx := context.Background()

	// Invalid ID
	_, err := service.GetRuleById(ctx, 0)
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput, got %v", err)
	}

	// UC29.1: ListRules (all rules, no filter)
	result, err := service.ListRules(ctx, domain.ReputationRulesListParams{})
	if err != nil {
		t.Fatalf("expected success, got error: %v", err)
	}
	if len(result.Data) != 2 {
		t.Errorf("expected 2 rules, got %d", len(result.Data))
	}
	if result.Total != 2 {
		t.Errorf("expected total=2, got %d", result.Total)
	}

	// Active only filter
	trueVal := true
	activeResult, err := service.ListRules(ctx, domain.ReputationRulesListParams{IsActive: &trueVal})
	if err != nil {
		t.Fatalf("expected success, got error: %v", err)
	}
	if len(activeResult.Data) != 1 {
		t.Errorf("expected 1 active rule, got %d", len(activeResult.Data))
	}

	// UC29.2: GetRuleById
	rule, err := service.GetRuleById(ctx, 1)
	if err != nil {
		t.Fatalf("expected success, got error: %v", err)
	}
	if rule.RuleCode != "POST_UPVOTED" {
		t.Errorf("expected POST_UPVOTED, got %s", rule.RuleCode)
	}

	// UC29.2: Not found
	_, err = service.GetRuleById(ctx, 999)
	if err != domain.ErrRuleNotFound {
		t.Errorf("expected ErrRuleNotFound, got %v", err)
	}
}

func TestCreateRule(t *testing.T) {
	_, _, _, _, service := setupReputationTest()
	ctx := context.Background()

	// Invalid input
	_, err := service.CreateRule(ctx, domain.CreateReputationRuleRequest{})
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput, got %v", err)
	}

	limit := 100
	req := domain.CreateReputationRuleRequest{
		RuleCode:    "BEST_ANSWER",
		RuleName:    "Accepted as Best Answer",
		EventType:   "ANSWER",
		PointsDelta: 25,
		DailyLimit:  &limit,
	}

	rule, err := service.CreateRule(ctx, req)
	if err != nil {
		t.Fatalf("expected success, got error: %v", err)
	}
	if rule.RuleCode != "BEST_ANSWER" || rule.PointsDelta != 25 {
		t.Errorf("unexpected rule created: %+v", rule)
	}

	// Duplicate rule code -> ErrRuleAlreadyExists
	_, err = service.CreateRule(ctx, req)
	if err != domain.ErrRuleAlreadyExists {
		t.Errorf("expected ErrRuleAlreadyExists for duplicate rule, got %v", err)
	}
}

func TestGetAccountAndHistory(t *testing.T) {
	_, _, accountRepo, _, service := setupReputationTest()
	ctx := context.Background()

	// Invalid userId
	_, err := service.GetAccountByUserId(ctx, 0)
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput, got %v", err)
	}

	_, err = service.GetHistory(ctx, 0, 10, 0)
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput, got %v", err)
	}

	// History when account does not exist
	emptyHist, err := service.GetHistory(ctx, 999, 10, 0)
	if err != nil {
		t.Fatalf("expected success, got %v", err)
	}
	if len(emptyHist.Transactions) != 0 {
		t.Errorf("expected 0 transactions, got %d", len(emptyHist.Transactions))
	}

	// Seed account with score 30
	accountRepo.accountsByUserId[5] = &domain.EngagementAccount{
		EngagementAccountId: 5,
		UserId:              5,
		ReputationScore:     30,
		IsActive:            true,
	}
	accountRepo.accountsById[5] = accountRepo.accountsByUserId[5]

	acc, err := service.GetAccountByUserId(ctx, 5)
	if err != nil {
		t.Fatalf("expected success, got error: %v", err)
	}
	if acc.ReputationScore != 30 {
		t.Errorf("expected 30 karma, got %d", acc.ReputationScore)
	}

	// History with limit normalization
	hist, err := service.GetHistory(ctx, 5, -1, -1)
	if err != nil {
		t.Fatalf("expected success, got error: %v", err)
	}
	if hist.CurrentScore != 30 {
		t.Errorf("expected history current score 30, got %d", hist.CurrentScore)
	}
}

func TestUpdateRule(t *testing.T) {
	ruleRepo, _, _, _, service := setupReputationTest()
	ctx := context.Background()

	// Seed a rule
	rule := &domain.ReputationRule{
		ReputationRuleId: 10,
		RuleCode:         "POST_UPVOTE",
		RuleName:         "Post Upvoted",
		EventType:        "POST_VOTE",
		PointsDelta:      5,
		IsActive:         true,
	}
	_ = ruleRepo.Create(ctx, rule)

	t.Run("InvalidID_ReturnsErrInvalidInput", func(t *testing.T) {
		_, err := service.UpdateRule(ctx, 0, domain.UpdateReputationRuleRequest{
			RuleName: "Test",
		})
		if err != domain.ErrInvalidInput {
			t.Errorf("expected ErrInvalidInput, got %v", err)
		}
	})

	t.Run("EmptyRuleName_ReturnsErrInvalidInput", func(t *testing.T) {
		_, err := service.UpdateRule(ctx, 10, domain.UpdateReputationRuleRequest{
			RuleName: "   ",
		})
		if err != domain.ErrInvalidInput {
			t.Errorf("expected ErrInvalidInput, got %v", err)
		}
	})

	t.Run("NegativeDailyLimit_ReturnsErrInvalidInput", func(t *testing.T) {
		negLimit := -10
		_, err := service.UpdateRule(ctx, 10, domain.UpdateReputationRuleRequest{
			RuleName:   "Post Upvoted",
			DailyLimit: &negLimit,
		})
		if err != domain.ErrInvalidInput {
			t.Errorf("expected ErrInvalidInput for negative daily limit, got %v", err)
		}
	})

	t.Run("NonExistentRule_ReturnsErrRuleNotFound", func(t *testing.T) {
		_, err := service.UpdateRule(ctx, 9999, domain.UpdateReputationRuleRequest{
			RuleName: "Non Existent",
		})
		if err != domain.ErrRuleNotFound {
			t.Errorf("expected ErrRuleNotFound, got %v", err)
		}
	})

	t.Run("SuccessfulUpdate_AllFieldsAndStaffTracking", func(t *testing.T) {
		desc := "Updated description for post upvote"
		dailyLimit := 50
		activeFalse := false
		staffId := int64(888)

		updated, err := service.UpdateRule(ctx, rule.ReputationRuleId, domain.UpdateReputationRuleRequest{
			RuleName:         "Post Upvoted Deluxe",
			PointsDelta:      10,
			DailyLimit:       &dailyLimit,
			Description:      &desc,
			IsActive:         &activeFalse,
			UpdatedByStaffId: &staffId,
		})
		if err != nil {
			t.Fatalf("expected success updating rule, got %v", err)
		}

		if updated.RuleName != "Post Upvoted Deluxe" {
			t.Errorf("expected updated name, got %s", updated.RuleName)
		}
		if updated.PointsDelta != 10 {
			t.Errorf("expected points delta 10, got %d", updated.PointsDelta)
		}
		if updated.DailyLimit == nil || *updated.DailyLimit != 50 {
			t.Errorf("expected daily limit 50, got %v", updated.DailyLimit)
		}
		if updated.Description == nil || *updated.Description != desc {
			t.Errorf("expected updated description, got %v", updated.Description)
		}
		if updated.IsActive != false {
			t.Errorf("expected isActive false, got true")
		}
		if updated.UpdatedByStaffId == nil || *updated.UpdatedByStaffId != staffId {
			t.Errorf("expected UpdatedByStaffId=%d, got %v", staffId, updated.UpdatedByStaffId)
		}
		// Verify rule code and event type remain immutable
		if updated.RuleCode != "POST_UPVOTE" {
			t.Errorf("expected rule code to remain POST_UPVOTE, got %s", updated.RuleCode)
		}
		if updated.EventType != "POST_VOTE" {
			t.Errorf("expected event type to remain POST_VOTE, got %s", updated.EventType)
		}
	})

	t.Run("SuccessfulUpdate_PenaltyDeltaAndNullDailyLimit", func(t *testing.T) {
		activeTrue := true
		updated, err := service.UpdateRule(ctx, rule.ReputationRuleId, domain.UpdateReputationRuleRequest{
			RuleName:    "Post Penalty",
			PointsDelta: -15,
			DailyLimit:  nil,
			IsActive:    &activeTrue,
		})
		if err != nil {
			t.Fatalf("expected success updating rule, got %v", err)
		}
		if updated.PointsDelta != -15 {
			t.Errorf("expected points delta -15, got %d", updated.PointsDelta)
		}
		if updated.DailyLimit != nil {
			t.Errorf("expected nil daily limit, got %v", updated.DailyLimit)
		}
		if !updated.IsActive {
			t.Errorf("expected isActive true, got false")
		}
	})
}

func TestGetRuleById(t *testing.T) {
	ruleRepo, _, _, _, service := setupReputationTest()
	ctx := context.Background()

	t.Run("InvalidID_ReturnsErrInvalidInput", func(t *testing.T) {
		_, err := service.GetRuleById(ctx, 0)
		if err != domain.ErrInvalidInput {
			t.Errorf("expected ErrInvalidInput, got %v", err)
		}

		_, err = service.GetRuleById(ctx, -5)
		if err != domain.ErrInvalidInput {
			t.Errorf("expected ErrInvalidInput for negative id, got %v", err)
		}
	})

	t.Run("NonExistentID_ReturnsErrRuleNotFound", func(t *testing.T) {
		_, err := service.GetRuleById(ctx, 7777)
		if err != domain.ErrRuleNotFound {
			t.Errorf("expected ErrRuleNotFound, got %v", err)
		}
	})

	t.Run("ExistingRule_ReturnsAllDetailFields", func(t *testing.T) {
		createdBy := int64(1001)
		updatedBy := int64(1002)
		dailyLimit := 150
		desc := "Earn karma when question is upvoted"
		now := time.Now().UTC()

		detailRule := &domain.ReputationRule{
			ReputationRuleId: 50,
			RuleCode:         "QUESTION_UPVOTED",
			RuleName:         "Question Upvoted",
			EventType:        "VOTE",
			PointsDelta:      15,
			DailyLimit:       &dailyLimit,
			Description:      &desc,
			IsActive:         true,
			CreatedByStaffId: &createdBy,
			UpdatedByStaffId: &updatedBy,
			CreatedAt:        now,
			UpdatedAt:        now,
		}
		_ = ruleRepo.Create(ctx, detailRule)

		rule, err := service.GetRuleById(ctx, 50)
		if err != nil {
			t.Fatalf("expected success getting rule, got %v", err)
		}
		if rule.RuleId != 50 {
			t.Errorf("expected RuleId=50, got %d", rule.RuleId)
		}
		if rule.RuleCode != "QUESTION_UPVOTED" {
			t.Errorf("expected RuleCode=QUESTION_UPVOTED, got %s", rule.RuleCode)
		}
		if rule.RuleName != "Question Upvoted" {
			t.Errorf("expected RuleName='Question Upvoted', got %s", rule.RuleName)
		}
		if rule.EventType != "VOTE" {
			t.Errorf("expected EventType=VOTE, got %s", rule.EventType)
		}
		if rule.PointsDelta != 15 {
			t.Errorf("expected PointsDelta=15, got %d", rule.PointsDelta)
		}
		if rule.DailyLimit == nil || *rule.DailyLimit != 150 {
			t.Errorf("expected DailyLimit=150, got %v", rule.DailyLimit)
		}
		if rule.Description == nil || *rule.Description != desc {
			t.Errorf("expected Description='%s', got %v", desc, rule.Description)
		}
		if !rule.IsActive {
			t.Errorf("expected IsActive=true, got false")
		}
		if rule.CreatedByStaffId == nil || *rule.CreatedByStaffId != createdBy {
			t.Errorf("expected CreatedByStaffId=%d, got %v", createdBy, rule.CreatedByStaffId)
		}
		if rule.UpdatedByStaffId == nil || *rule.UpdatedByStaffId != updatedBy {
			t.Errorf("expected UpdatedByStaffId=%d, got %v", updatedBy, rule.UpdatedByStaffId)
		}
	})
}

func TestListRules_Filters(t *testing.T) {
	ruleRepo, _, _, _, service := setupReputationTest()
	ctx := context.Background()

	// Seed additional rules for filter testing
	inactiveRule := &domain.ReputationRule{
		ReputationRuleId: 99,
		RuleCode:         "DEPRECATED_ACTION",
		RuleName:         "Deprecated Action",
		EventType:        "CUSTOM",
		PointsDelta:      1,
		IsActive:         false,
	}
	voteRule := &domain.ReputationRule{
		ReputationRuleId: 100,
		RuleCode:         "COMMENT_UPVOTE",
		RuleName:         "Comment Upvoted",
		EventType:        "VOTE",
		PointsDelta:      3,
		IsActive:         true,
	}
	_ = ruleRepo.Create(ctx, inactiveRule)
	_ = ruleRepo.Create(ctx, voteRule)
	// Now we have 4 rules: POST_UPVOTED(active,VOTE), inactive(active,VOTE), DEPRECATED_ACTION(inactive), COMMENT_UPVOTE(active,VOTE)

	t.Run("NoFilter_ReturnsAll", func(t *testing.T) {
		result, err := service.ListRules(ctx, domain.ReputationRulesListParams{})
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if result.Total < 3 {
			t.Errorf("expected at least 3 rules, got total=%d", result.Total)
		}
		if result.Page != 1 {
			t.Errorf("expected default page=1, got %d", result.Page)
		}
		if result.PageSize != 20 {
			t.Errorf("expected default page_size=20, got %d", result.PageSize)
		}
	})

	t.Run("FilterByIsActive_True", func(t *testing.T) {
		isActive := true
		result, err := service.ListRules(ctx, domain.ReputationRulesListParams{IsActive: &isActive})
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		for _, r := range result.Data {
			if !r.IsActive {
				t.Errorf("expected only active rules, found inactive: %s", r.RuleCode)
			}
		}
	})

	t.Run("FilterByIsActive_False", func(t *testing.T) {
		isActive := false
		result, err := service.ListRules(ctx, domain.ReputationRulesListParams{IsActive: &isActive})
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		for _, r := range result.Data {
			if r.IsActive {
				t.Errorf("expected only inactive rules, found active: %s", r.RuleCode)
			}
		}
		if result.Total < 1 {
			t.Errorf("expected at least 1 inactive rule, got 0")
		}
	})

	t.Run("FilterByEventType", func(t *testing.T) {
		result, err := service.ListRules(ctx, domain.ReputationRulesListParams{EventType: "CUSTOM"})
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		for _, r := range result.Data {
			if r.EventType != "CUSTOM" {
				t.Errorf("expected CUSTOM event_type, got %s", r.EventType)
			}
		}
		if result.Total != 1 {
			t.Errorf("expected 1 CUSTOM rule, got %d", result.Total)
		}
	})

	t.Run("FilterByKeyword_MatchesRuleCode", func(t *testing.T) {
		result, err := service.ListRules(ctx, domain.ReputationRulesListParams{Keyword: "COMMENT"})
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if result.Total < 1 {
			t.Errorf("expected at least 1 result for keyword COMMENT, got 0")
		}
		for _, r := range result.Data {
			found := strings.Contains(strings.ToLower(r.RuleCode), "comment") ||
				strings.Contains(strings.ToLower(r.RuleName), "comment")
			if !found {
				t.Errorf("rule %s does not match keyword COMMENT", r.RuleCode)
			}
		}
	})

	t.Run("FilterByKeyword_NoMatch", func(t *testing.T) {
		result, err := service.ListRules(ctx, domain.ReputationRulesListParams{Keyword: "XYZNOTEXIST"})
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if result.Total != 0 {
			t.Errorf("expected 0 results for unknown keyword, got %d", result.Total)
		}
	})

	t.Run("Pagination_PageSize1", func(t *testing.T) {
		result, err := service.ListRules(ctx, domain.ReputationRulesListParams{Page: 1, PageSize: 1})
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if len(result.Data) != 1 {
			t.Errorf("expected 1 item per page, got %d", len(result.Data))
		}
		if result.PageSize != 1 {
			t.Errorf("expected page_size=1 in response, got %d", result.PageSize)
		}
	})

	t.Run("Pagination_PageOutOfRange", func(t *testing.T) {
		result, err := service.ListRules(ctx, domain.ReputationRulesListParams{Page: 9999, PageSize: 20})
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if len(result.Data) != 0 {
			t.Errorf("expected 0 items for out-of-range page, got %d", len(result.Data))
		}
	})

	t.Run("PageSizeAboveMax_ClampedTo100", func(t *testing.T) {
		result, err := service.ListRules(ctx, domain.ReputationRulesListParams{PageSize: 9999})
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if result.PageSize != 100 {
			t.Errorf("expected page_size clamped to 100, got %d", result.PageSize)
		}
	})

	t.Run("CombinedFilter_ActiveAndKeyword", func(t *testing.T) {
		isActive := true
		result, err := service.ListRules(ctx, domain.ReputationRulesListParams{
			IsActive: &isActive,
			Keyword:  "upvot",
		})
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		for _, r := range result.Data {
			if !r.IsActive {
				t.Errorf("expected only active rules, got inactive: %s", r.RuleCode)
			}
			found := strings.Contains(strings.ToLower(r.RuleCode), "upvot") ||
				strings.Contains(strings.ToLower(r.RuleName), "upvot")
			if !found {
				t.Errorf("rule %s does not match keyword upvot", r.RuleCode)
			}
		}
	})
}

