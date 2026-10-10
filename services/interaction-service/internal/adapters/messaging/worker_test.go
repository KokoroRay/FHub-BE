package messaging_test

import (
	"context"
	"sync"
	"testing"
	"time"

	"github.com/fhub/interaction-service/internal/adapters/messaging"
	"github.com/fhub/interaction-service/internal/core/domain"
)

type MockRepServiceForWorker struct {
	mu              sync.Mutex
	done            chan struct{}
	processedEvents []domain.ProcessReputationEventRequest
}

func (m *MockRepServiceForWorker) ProcessEvent(ctx context.Context, req domain.ProcessReputationEventRequest) (*domain.ReputationTransactionResponse, error) {
	m.mu.Lock()
	m.processedEvents = append(m.processedEvents, req)
	if m.done != nil {
		select {
		case m.done <- struct{}{}:
		default:
		}
	}
	m.mu.Unlock()
	return &domain.ReputationTransactionResponse{
		UserId:        req.UserId,
		PointsDelta:   10,
		NewReputation: 10,
	}, nil
}

func (m *MockRepServiceForWorker) GetAccountByUserId(ctx context.Context, userId int64) (*domain.EngagementAccountResponse, error) {
	return nil, nil
}
func (m *MockRepServiceForWorker) GetHistory(ctx context.Context, userId int64, limit int, offset int) (*domain.ReputationHistoryResponse, error) {
	return nil, nil
}
func (m *MockRepServiceForWorker) CreateRule(ctx context.Context, req domain.CreateReputationRuleRequest) (*domain.ReputationRuleResponse, error) {
	return nil, nil
}
func (m *MockRepServiceForWorker) UpdateRule(ctx context.Context, ruleId int64, req domain.UpdateReputationRuleRequest) (*domain.ReputationRuleResponse, error) {
	return nil, nil
}
func (m *MockRepServiceForWorker) ListRules(ctx context.Context, params domain.ReputationRulesListParams) (*domain.PagedReputationRulesResult, error) {
	return nil, nil
}
func (m *MockRepServiceForWorker) GetRuleById(ctx context.Context, id int64) (*domain.ReputationRuleResponse, error) {
	return nil, nil
}

type MockBadgeServiceForWorker struct {
	mu               sync.Mutex
	done             chan struct{}
	evaluatedUserIds []int64
}

func (m *MockBadgeServiceForWorker) EvaluateAndAward(ctx context.Context, userId int64) (*domain.BadgeEvaluationResult, error) {
	m.mu.Lock()
	m.evaluatedUserIds = append(m.evaluatedUserIds, userId)
	if m.done != nil {
		select {
		case m.done <- struct{}{}:
		default:
		}
	}
	m.mu.Unlock()
	return &domain.BadgeEvaluationResult{
		UserId:       userId,
		CurrentKarma: 50,
	}, nil
}

func (m *MockBadgeServiceForWorker) AwardManual(ctx context.Context, adminId int64, req domain.AwardBadgeRequest) (*domain.UserBadgeResponse, error) {
	return nil, nil
}
func (m *MockBadgeServiceForWorker) RevokeBadge(ctx context.Context, adminId int64, req domain.RevokeBadgeRequest) error {
	return nil
}
func (m *MockBadgeServiceForWorker) GetUserBadges(ctx context.Context, userId int64) ([]domain.UserBadgeResponse, error) {
	return nil, nil
}
func (m *MockBadgeServiceForWorker) CreateBadge(ctx context.Context, req domain.CreateBadgeRequest) (*domain.BadgeResponse, error) {
	return nil, nil
}
func (m *MockBadgeServiceForWorker) UpdateBadge(ctx context.Context, badgeId int64, req domain.UpdateBadgeRequest) (*domain.BadgeResponse, error) {
	return nil, nil
}
func (m *MockBadgeServiceForWorker) DeleteBadge(ctx context.Context, badgeId int64) error {
	return nil
}
func (m *MockBadgeServiceForWorker) GetBadgeById(ctx context.Context, badgeId int64) (*domain.BadgeResponse, error) {
	return nil, nil
}
func (m *MockBadgeServiceForWorker) ListBadges(ctx context.Context, params domain.BadgeListParams) (*domain.PagedBadgesResult, error) {
	return nil, nil
}

func TestKarmaEventProcessor_WorkerProcessesEvent(t *testing.T) {
	bus := messaging.NewInMemoryEventBus(10)
	doneChan := make(chan struct{}, 1)
	repService := &MockRepServiceForWorker{done: doneChan}

	worker := messaging.NewKarmaEventProcessor(bus, repService, 1)
	ctx, cancel := context.WithCancel(context.Background())
	defer cancel()

	worker.Start(ctx)

	// Publish event
	voteId := int64(202)
	err := bus.PublishReputationEvent(ctx, domain.ProcessReputationEventRequest{
		UserId:   77,
		RuleCode: "POST_UPVOTED",
		VoteId:   &voteId,
	})
	if err != nil {
		t.Fatalf("failed to publish event: %v", err)
	}

	// Wait for worker to finish processing event
	select {
	case <-doneChan:
	case <-time.After(2 * time.Second):
		t.Fatal("timed out waiting for worker to process reputation event")
	}

	worker.Stop()
	bus.Close()

	repService.mu.Lock()
	defer repService.mu.Unlock()

	if len(repService.processedEvents) != 1 {
		t.Fatalf("expected 1 processed event, got %d", len(repService.processedEvents))
	}
	if repService.processedEvents[0].UserId != 77 || *repService.processedEvents[0].VoteId != 202 {
		t.Errorf("unexpected event received: %+v", repService.processedEvents[0])
	}
}

func TestBadgeEvaluatorWorker_WorkerEvaluatesBadges(t *testing.T) {
	bus := messaging.NewInMemoryEventBus(10)
	doneChan := make(chan struct{}, 1)
	badgeService := &MockBadgeServiceForWorker{done: doneChan}

	worker := messaging.NewBadgeEvaluatorWorker(bus, badgeService, 1)
	ctx, cancel := context.WithCancel(context.Background())
	defer cancel()

	worker.Start(ctx)

	// Publish evaluation request
	err := bus.PublishBadgeEvaluation(ctx, 88)
	if err != nil {
		t.Fatalf("failed to publish evaluation: %v", err)
	}

	// Wait for worker to finish processing evaluation
	select {
	case <-doneChan:
	case <-time.After(2 * time.Second):
		t.Fatal("timed out waiting for worker to evaluate badge")
	}

	worker.Stop()
	bus.Close()

	badgeService.mu.Lock()
	defer badgeService.mu.Unlock()

	if len(badgeService.evaluatedUserIds) != 1 {
		t.Fatalf("expected 1 evaluated user, got %d", len(badgeService.evaluatedUserIds))
	}
	if badgeService.evaluatedUserIds[0] != 88 {
		t.Errorf("expected user 88, got %d", badgeService.evaluatedUserIds[0])
	}
}
