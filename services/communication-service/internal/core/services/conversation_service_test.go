package services_test

import (
	"context"
	"errors"
	"testing"
	"time"

	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/internal/core/services"
	"gorm.io/gorm"
)

// mockConversationRepository giả lập ports.IConversationRepository
type mockConversationRepository struct {
	findDirectConversationBetweenFn   func(ctx context.Context, accountId1, accountId2 int64) (*domain.Conversation, error)
	createDirectConversationFn        func(ctx context.Context, conv *domain.Conversation, participantAccountIds []int64) (*domain.Conversation, error)
	listConversationsForAccountFn     func(ctx context.Context, accountId int64, pageNumber, pageSize int) ([]*ports.ConversationSummaryItem, int64, error)
	getConversationByIDFn             func(ctx context.Context, conversationId int64) (*domain.Conversation, error)
	getParticipantsByConversationIDFn func(ctx context.Context, conversationId int64) ([]*domain.ConversationParticipant, error)
	isParticipantFn                   func(ctx context.Context, conversationId int64, accountId int64) (bool, error)
	deleteConversationForAccountFn    func(ctx context.Context, conversationId int64, accountId int64) error
	clearAllConversationsForAccountFn func(ctx context.Context, accountId int64) error
}

func (m *mockConversationRepository) FindDirectConversationBetween(ctx context.Context, accountId1, accountId2 int64) (*domain.Conversation, error) {
	if m.findDirectConversationBetweenFn != nil {
		return m.findDirectConversationBetweenFn(ctx, accountId1, accountId2)
	}
	return nil, gorm.ErrRecordNotFound
}

func (m *mockConversationRepository) CreateDirectConversation(ctx context.Context, conv *domain.Conversation, participantAccountIds []int64) (*domain.Conversation, error) {
	if m.createDirectConversationFn != nil {
		return m.createDirectConversationFn(ctx, conv, participantAccountIds)
	}
	conv.ConversationId = 1
	return conv, nil
}

func (m *mockConversationRepository) ListConversationsForAccount(ctx context.Context, accountId int64, pageNumber, pageSize int) ([]*ports.ConversationSummaryItem, int64, error) {
	if m.listConversationsForAccountFn != nil {
		return m.listConversationsForAccountFn(ctx, accountId, pageNumber, pageSize)
	}
	return nil, 0, nil
}

func (m *mockConversationRepository) GetConversationByID(ctx context.Context, conversationId int64) (*domain.Conversation, error) {
	if m.getConversationByIDFn != nil {
		return m.getConversationByIDFn(ctx, conversationId)
	}
	return nil, gorm.ErrRecordNotFound
}

func (m *mockConversationRepository) GetParticipantsByConversationID(ctx context.Context, conversationId int64) ([]*domain.ConversationParticipant, error) {
	if m.getParticipantsByConversationIDFn != nil {
		return m.getParticipantsByConversationIDFn(ctx, conversationId)
	}
	return nil, nil
}

func (m *mockConversationRepository) IsParticipant(ctx context.Context, conversationId int64, accountId int64) (bool, error) {
	if m.isParticipantFn != nil {
		return m.isParticipantFn(ctx, conversationId, accountId)
	}
	return false, nil
}

func (m *mockConversationRepository) DeleteConversationForAccount(ctx context.Context, conversationId int64, accountId int64) error {
	if m.deleteConversationForAccountFn != nil {
		return m.deleteConversationForAccountFn(ctx, conversationId, accountId)
	}
	return nil
}

func (m *mockConversationRepository) ClearAllConversationsForAccount(ctx context.Context, accountId int64) error {
	if m.clearAllConversationsForAccountFn != nil {
		return m.clearAllConversationsForAccountFn(ctx, accountId)
	}
	return nil
}

// ─────────────────────────────────────────────────────────────────────────────
// Tests for ConversationService
// ─────────────────────────────────────────────────────────────────────────────

func TestConversationService_CreateConversation_SelfError(t *testing.T) {
	blockRepo := &mockBlockRepository{
		getOrCreateAccountByUserIDFn: func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100, UserId: &userID, AllowDirectMessages: true}, nil
		},
		getAccountByIDFn: func(ctx context.Context, accountID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100, AllowDirectMessages: true}, nil
		},
	}
	convRepo := &mockConversationRepository{}
	svc := services.NewConversationService(convRepo, blockRepo)

	targetAcc := int64(100)
	_, err := svc.CreateConversation(context.Background(), 1, ports.CreateConversationRequest{
		TargetAccountId: &targetAcc,
	})
	if !errors.Is(err, services.ErrCannotMessageSelf) {
		t.Fatalf("expected ErrCannotMessageSelf, got: %v", err)
	}
}

func TestConversationService_CreateConversation_BlockedError(t *testing.T) {
	blockRepo := &mockBlockRepository{
		getOrCreateAccountByUserIDFn: func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100, UserId: &userID, AllowDirectMessages: true}, nil
		},
		getAccountByIDFn: func(ctx context.Context, accountID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 200, AllowDirectMessages: true}, nil
		},
		isBlockedBidirectionalFn: func(ctx context.Context, accountId1, accountId2 int64) (bool, error) {
			return true, nil // Có quan hệ chặn
		},
	}
	convRepo := &mockConversationRepository{}
	svc := services.NewConversationService(convRepo, blockRepo)

	targetAcc := int64(200)
	_, err := svc.CreateConversation(context.Background(), 1, ports.CreateConversationRequest{
		TargetAccountId: &targetAcc,
	})
	if !errors.Is(err, services.ErrUserBlocked) {
		t.Fatalf("expected ErrUserBlocked, got: %v", err)
	}
}

func TestConversationService_CreateConversation_DMDisabled(t *testing.T) {
	blockRepo := &mockBlockRepository{
		getOrCreateAccountByUserIDFn: func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100, UserId: &userID, AllowDirectMessages: true}, nil
		},
		getAccountByIDFn: func(ctx context.Context, accountID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 200, AllowDirectMessages: false}, nil // Đã tắt DM
		},
		isBlockedBidirectionalFn: func(ctx context.Context, accountId1, accountId2 int64) (bool, error) {
			return false, nil
		},
	}
	convRepo := &mockConversationRepository{}
	svc := services.NewConversationService(convRepo, blockRepo)

	targetAcc := int64(200)
	_, err := svc.CreateConversation(context.Background(), 1, ports.CreateConversationRequest{
		TargetAccountId: &targetAcc,
	})
	if !errors.Is(err, services.ErrDirectMessageDisabled) {
		t.Fatalf("expected ErrDirectMessageDisabled, got: %v", err)
	}
}

func TestConversationService_CreateConversation_AntiDuplicateExisting(t *testing.T) {
	blockRepo := &mockBlockRepository{
		getOrCreateAccountByUserIDFn: func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100, UserId: &userID, AllowDirectMessages: true}, nil
		},
		getAccountByIDFn: func(ctx context.Context, accountID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 200, AllowDirectMessages: true}, nil
		},
		isBlockedBidirectionalFn: func(ctx context.Context, accountId1, accountId2 int64) (bool, error) {
			return false, nil
		},
	}
	existingConv := &domain.Conversation{
		ConversationId:     42,
		CreatedByAccountId: 100,
		ConversationType:   "DIRECT",
		IsActive:           true,
	}
	convRepo := &mockConversationRepository{
		findDirectConversationBetweenFn: func(ctx context.Context, accountId1, accountId2 int64) (*domain.Conversation, error) {
			return existingConv, nil
		},
		getParticipantsByConversationIDFn: func(ctx context.Context, conversationId int64) ([]*domain.ConversationParticipant, error) {
			return []*domain.ConversationParticipant{
				{CommunicationAccountId: 100, ConversationId: 42},
				{CommunicationAccountId: 200, ConversationId: 42},
			}, nil
		},
	}
	svc := services.NewConversationService(convRepo, blockRepo)

	targetAcc := int64(200)
	detail, err := svc.CreateConversation(context.Background(), 1, ports.CreateConversationRequest{
		TargetAccountId: &targetAcc,
	})
	if err != nil {
		t.Fatalf("expected nil error, got: %v", err)
	}
	if detail.ConversationId != 42 {
		t.Errorf("expected existing conversationId 42, got %d", detail.ConversationId)
	}
}

func TestConversationService_CreateConversation_SuccessNew(t *testing.T) {
	blockRepo := &mockBlockRepository{
		getOrCreateAccountByUserIDFn: func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100, UserId: &userID, AllowDirectMessages: true}, nil
		},
		getAccountByIDFn: func(ctx context.Context, accountID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 200, AllowDirectMessages: true}, nil
		},
		isBlockedBidirectionalFn: func(ctx context.Context, accountId1, accountId2 int64) (bool, error) {
			return false, nil
		},
	}
	convRepo := &mockConversationRepository{
		findDirectConversationBetweenFn: func(ctx context.Context, accountId1, accountId2 int64) (*domain.Conversation, error) {
			return nil, gorm.ErrRecordNotFound
		},
		createDirectConversationFn: func(ctx context.Context, conv *domain.Conversation, participantAccountIds []int64) (*domain.Conversation, error) {
			conv.ConversationId = 99
			return conv, nil
		},
		getParticipantsByConversationIDFn: func(ctx context.Context, conversationId int64) ([]*domain.ConversationParticipant, error) {
			return []*domain.ConversationParticipant{
				{CommunicationAccountId: 100, ConversationId: 99},
				{CommunicationAccountId: 200, ConversationId: 99},
			}, nil
		},
	}
	svc := services.NewConversationService(convRepo, blockRepo)

	targetAcc := int64(200)
	detail, err := svc.CreateConversation(context.Background(), 1, ports.CreateConversationRequest{
		TargetAccountId: &targetAcc,
	})
	if err != nil {
		t.Fatalf("expected nil error, got: %v", err)
	}
	if detail.ConversationId != 99 {
		t.Errorf("expected new conversationId 99, got %d", detail.ConversationId)
	}
}

func TestConversationService_ListConversations(t *testing.T) {
	blockRepo := &mockBlockRepository{
		getOrCreateAccountByUserIDFn: func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100, UserId: &userID}, nil
		},
	}
	convRepo := &mockConversationRepository{
		listConversationsForAccountFn: func(ctx context.Context, accountId int64, pageNumber, pageSize int) ([]*ports.ConversationSummaryItem, int64, error) {
			return []*ports.ConversationSummaryItem{
				{ConversationId: 1, ConversationType: "DIRECT", UnreadCount: 2},
			}, 1, nil
		},
	}
	svc := services.NewConversationService(convRepo, blockRepo)

	res, err := svc.ListConversations(context.Background(), 1, 1, 10)
	if err != nil {
		t.Fatalf("expected nil error, got: %v", err)
	}
	if res.TotalCount != 1 || len(res.Items) != 1 {
		t.Errorf("expected 1 conversation, got %d", len(res.Items))
	}
}

func TestConversationService_GetConversationDetail_NotParticipant(t *testing.T) {
	blockRepo := &mockBlockRepository{
		getOrCreateAccountByUserIDFn: func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100, UserId: &userID}, nil
		},
	}
	convRepo := &mockConversationRepository{
		isParticipantFn: func(ctx context.Context, conversationId int64, accountId int64) (bool, error) {
			return false, nil // Not a participant!
		},
	}
	svc := services.NewConversationService(convRepo, blockRepo)

	_, err := svc.GetConversationDetail(context.Background(), 1, 10)
	if !errors.Is(err, services.ErrNotParticipant) {
		t.Fatalf("expected ErrNotParticipant, got: %v", err)
	}
}

func TestConversationService_GetConversationDetail_Success(t *testing.T) {
	blockRepo := &mockBlockRepository{
		getOrCreateAccountByUserIDFn: func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100, UserId: &userID}, nil
		},
		isBlockedBidirectionalFn: func(ctx context.Context, accountId1, accountId2 int64) (bool, error) {
			return false, nil
		},
	}
	now := time.Now()
	convRepo := &mockConversationRepository{
		isParticipantFn: func(ctx context.Context, conversationId int64, accountId int64) (bool, error) {
			return true, nil
		},
		getConversationByIDFn: func(ctx context.Context, conversationId int64) (*domain.Conversation, error) {
			return &domain.Conversation{
				ConversationId:   10,
				ConversationType: "DIRECT",
				IsActive:         true,
				CreatedAt:        now,
			}, nil
		},
		getParticipantsByConversationIDFn: func(ctx context.Context, conversationId int64) ([]*domain.ConversationParticipant, error) {
			return []*domain.ConversationParticipant{
				{CommunicationAccountId: 100, ConversationId: 10},
				{CommunicationAccountId: 200, ConversationId: 10},
			}, nil
		},
	}
	svc := services.NewConversationService(convRepo, blockRepo)

	detail, err := svc.GetConversationDetail(context.Background(), 1, 10)
	if err != nil {
		t.Fatalf("expected nil error, got: %v", err)
	}
	if detail.ConversationId != 10 {
		t.Errorf("expected conversationId 10, got %d", detail.ConversationId)
	}
	if len(detail.Participants) != 2 {
		t.Errorf("expected 2 participants, got %d", len(detail.Participants))
	}
	if detail.IsBlocked {
		t.Errorf("expected IsBlocked false")
	}
}
