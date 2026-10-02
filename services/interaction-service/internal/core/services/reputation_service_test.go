package services_test

import (
	"context"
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

func (m *MockReputationRuleRepo) List(ctx context.Context) ([]domain.ReputationRule, error) {
	return m.allRules, nil
}

func (m *MockReputationRuleRepo) ListActive(ctx context.Context) ([]domain.ReputationRule, error) {
	var active []domain.ReputationRule
	for _, r := range m.allRules {
		if r.IsActive {
			active = append(active, r)
		}
	}
	return active, nil
}

func (m *MockReputationRuleRepo) Create(ctx context.Context, rule *domain.ReputationRule) error {
	if m.createErr != nil {
		return m.createErr
	}
	rule.ReputationRuleId = int64(len(m.allRules) + 1)
	m.allRules = append(m.allRules, *rule)
	m.rulesByCode[rule.RuleCode] = rule
	m.rulesById[rule.ReputationRuleId] = rule
	return nil
}

func (m *MockReputationRuleRepo) Update(ctx context.Context, rule *domain.ReputationRule) error {
	return m.updateErr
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

	// UC29.1: ListRules
	rules, err := service.ListRules(ctx)
	if err != nil {
		t.Fatalf("expected success, got error: %v", err)
	}
	if len(rules) != 1 { // only 1 active rule
		t.Errorf("expected 1 active rule, got %d", len(rules))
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

	// Duplicate rule code
	_, err = service.CreateRule(ctx, req)
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput for duplicate rule, got %v", err)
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
