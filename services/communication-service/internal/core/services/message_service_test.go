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

// mockMessageRepository giả lập ports.IMessageRepository
type mockMessageRepository struct {
	createMessageFn       func(ctx context.Context, msg *domain.Message) error
	listMessagesFn        func(ctx context.Context, conversationId int64, pageNumber, pageSize int) ([]*domain.Message, int64, error)
	getMessageByIDFn      func(ctx context.Context, messageId int64) (*domain.Message, error)
	softDeleteMessageFn   func(ctx context.Context, messageId int64, senderAccountId int64) error
	updateLastReadAtFn    func(ctx context.Context, conversationId int64, accountId int64) error
	updateLastMessageAtFn func(ctx context.Context, conversationId int64, sentAt time.Time) error
}

func (m *mockMessageRepository) CreateMessage(ctx context.Context, msg *domain.Message) error {
	if m.createMessageFn != nil {
		return m.createMessageFn(ctx, msg)
	}
	msg.MessageId = 1
	return nil
}

func (m *mockMessageRepository) ListMessages(ctx context.Context, conversationId int64, pageNumber, pageSize int) ([]*domain.Message, int64, error) {
	if m.listMessagesFn != nil {
		return m.listMessagesFn(ctx, conversationId, pageNumber, pageSize)
	}
	return nil, 0, nil
}

func (m *mockMessageRepository) GetMessageByID(ctx context.Context, messageId int64) (*domain.Message, error) {
	if m.getMessageByIDFn != nil {
		return m.getMessageByIDFn(ctx, messageId)
	}
	return nil, gorm.ErrRecordNotFound
}

func (m *mockMessageRepository) SoftDeleteMessage(ctx context.Context, messageId int64, senderAccountId int64) error {
	if m.softDeleteMessageFn != nil {
		return m.softDeleteMessageFn(ctx, messageId, senderAccountId)
	}
	return nil
}

func (m *mockMessageRepository) UpdateLastReadAt(ctx context.Context, conversationId int64, accountId int64) error {
	if m.updateLastReadAtFn != nil {
		return m.updateLastReadAtFn(ctx, conversationId, accountId)
	}
	return nil
}

func (m *mockMessageRepository) UpdateLastMessageAt(ctx context.Context, conversationId int64, sentAt time.Time) error {
	if m.updateLastMessageAtFn != nil {
		return m.updateLastMessageAtFn(ctx, conversationId, sentAt)
	}
	return nil
}

// ─────────────────────────────────────────────────────────────────────────────
// Tests for MessageService
// ─────────────────────────────────────────────────────────────────────────────

func TestMessageService_SendMessage_NotParticipant(t *testing.T) {
	blockRepo := &mockBlockRepository{
		getOrCreateAccountByUserIDFn: func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100, UserId: &userID}, nil
		},
	}
	convRepo := &mockConversationRepository{
		isParticipantFn: func(ctx context.Context, conversationId int64, accountId int64) (bool, error) {
			return false, nil // Not participant
		},
	}
	msgRepo := &mockMessageRepository{}
	svc := services.NewMessageService(msgRepo, convRepo, blockRepo)

	body := "Hello"
	_, err := svc.SendMessage(context.Background(), 1, 10, ports.SendMessageRequest{Body: &body})
	if !errors.Is(err, services.ErrNotParticipant) {
		t.Fatalf("expected ErrNotParticipant, got: %v", err)
	}
}

func TestMessageService_SendMessage_ValidationEmpty(t *testing.T) {
	blockRepo := &mockBlockRepository{
		getOrCreateAccountByUserIDFn: func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100, UserId: &userID}, nil
		},
	}
	convRepo := &mockConversationRepository{
		isParticipantFn: func(ctx context.Context, conversationId int64, accountId int64) (bool, error) {
			return true, nil
		},
		getConversationByIDFn: func(ctx context.Context, conversationId int64) (*domain.Conversation, error) {
			return &domain.Conversation{ConversationId: conversationId, IsActive: true}, nil
		},
	}
	msgRepo := &mockMessageRepository{}
	svc := services.NewMessageService(msgRepo, convRepo, blockRepo)

	empty := "   "
	_, err := svc.SendMessage(context.Background(), 1, 10, ports.SendMessageRequest{Body: &empty})
	if !errors.Is(err, services.ErrMessageValidation) {
		t.Fatalf("expected ErrMessageValidation, got: %v", err)
	}
}

func TestMessageService_SendMessage_BlockedError(t *testing.T) {
	blockRepo := &mockBlockRepository{
		getOrCreateAccountByUserIDFn: func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100, UserId: &userID}, nil
		},
		isBlockedBidirectionalFn: func(ctx context.Context, accountId1, accountId2 int64) (bool, error) {
			return true, nil // Blocked
		},
	}
	convRepo := &mockConversationRepository{
		isParticipantFn: func(ctx context.Context, conversationId int64, accountId int64) (bool, error) {
			return true, nil
		},
		getConversationByIDFn: func(ctx context.Context, conversationId int64) (*domain.Conversation, error) {
			return &domain.Conversation{ConversationId: conversationId, ConversationType: "DIRECT", IsActive: true}, nil
		},
		getParticipantsByConversationIDFn: func(ctx context.Context, conversationId int64) ([]*domain.ConversationParticipant, error) {
			return []*domain.ConversationParticipant{
				{CommunicationAccountId: 100, ConversationId: conversationId},
				{CommunicationAccountId: 200, ConversationId: conversationId},
			}, nil
		},
	}
	msgRepo := &mockMessageRepository{}
	svc := services.NewMessageService(msgRepo, convRepo, blockRepo)

	body := "Hello"
	_, err := svc.SendMessage(context.Background(), 1, 10, ports.SendMessageRequest{Body: &body})
	if !errors.Is(err, services.ErrUserBlocked) {
		t.Fatalf("expected ErrUserBlocked, got: %v", err)
	}
}

func TestMessageService_SendMessage_Success(t *testing.T) {
	blockRepo := &mockBlockRepository{
		getOrCreateAccountByUserIDFn: func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100, UserId: &userID}, nil
		},
		isBlockedBidirectionalFn: func(ctx context.Context, accountId1, accountId2 int64) (bool, error) {
			return false, nil
		},
	}
	convRepo := &mockConversationRepository{
		isParticipantFn: func(ctx context.Context, conversationId int64, accountId int64) (bool, error) {
			return true, nil
		},
		getConversationByIDFn: func(ctx context.Context, conversationId int64) (*domain.Conversation, error) {
			return &domain.Conversation{ConversationId: conversationId, ConversationType: "DIRECT", IsActive: true}, nil
		},
		getParticipantsByConversationIDFn: func(ctx context.Context, conversationId int64) ([]*domain.ConversationParticipant, error) {
			return []*domain.ConversationParticipant{
				{CommunicationAccountId: 100, ConversationId: conversationId},
				{
					CommunicationAccountId: 200,
					ConversationId:         conversationId,
					CommunicationAccount:   &domain.CommunicationAccount{CommunicationAccountId: 200, AllowDirectMessages: true},
				},
			}, nil
		},
	}
	created := false
	msgRepo := &mockMessageRepository{
		createMessageFn: func(ctx context.Context, msg *domain.Message) error {
			created = true
			msg.MessageId = 42
			return nil
		},
	}
	svc := services.NewMessageService(msgRepo, convRepo, blockRepo)

	body := "Hello there!"
	msg, err := svc.SendMessage(context.Background(), 1, 10, ports.SendMessageRequest{Body: &body})
	if err != nil {
		t.Fatalf("expected nil error, got: %v", err)
	}
	if !created || msg.MessageId != 42 {
		t.Errorf("expected message created with ID 42, got %v", msg)
	}
}

func TestMessageService_ListMessages_SuccessWithDeleted(t *testing.T) {
	blockRepo := &mockBlockRepository{
		getOrCreateAccountByUserIDFn: func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100, UserId: &userID}, nil
		},
	}
	convRepo := &mockConversationRepository{
		isParticipantFn: func(ctx context.Context, conversationId int64, accountId int64) (bool, error) {
			return true, nil
		},
	}
	body1 := "Original message"
	body2 := "Deleted message"
	delTime := time.Now()
	msgRepo := &mockMessageRepository{
		listMessagesFn: func(ctx context.Context, conversationId int64, pageNumber, pageSize int) ([]*domain.Message, int64, error) {
			return []*domain.Message{
				{MessageId: 1, ConversationId: conversationId, SenderAccountId: 100, Body: &body1, SentAt: time.Now()},
				{MessageId: 2, ConversationId: conversationId, SenderAccountId: 200, Body: &body2, SentAt: time.Now(), DeletedAt: &delTime},
			}, 2, nil
		},
	}
	svc := services.NewMessageService(msgRepo, convRepo, blockRepo)

	res, err := svc.ListMessages(context.Background(), 1, 10, 1, 20)
	if err != nil {
		t.Fatalf("expected nil error, got: %v", err)
	}
	if res.TotalCount != 2 || len(res.Items) != 2 {
		t.Fatalf("expected 2 items, got %d", len(res.Items))
	}
	if !res.Items[0].IsMine {
		t.Errorf("expected item 0 IsMine to be true")
	}
	if res.Items[1].IsMine {
		t.Errorf("expected item 1 IsMine to be false")
	}
	if *res.Items[1].Body != "[Tin nhắn đã được thu hồi]" {
		t.Errorf("expected revoked placeholder, got: %s", *res.Items[1].Body)
	}
}

func TestMessageService_DeleteMessage_UnauthorizedDelete(t *testing.T) {
	blockRepo := &mockBlockRepository{
		getOrCreateAccountByUserIDFn: func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100, UserId: &userID}, nil
		},
	}
	convRepo := &mockConversationRepository{
		isParticipantFn: func(ctx context.Context, conversationId int64, accountId int64) (bool, error) {
			return true, nil
		},
	}
	msgRepo := &mockMessageRepository{
		getMessageByIDFn: func(ctx context.Context, messageId int64) (*domain.Message, error) {
			return &domain.Message{
				MessageId:       messageId,
				ConversationId:  10,
				SenderAccountId: 200, // Different sender!
			}, nil
		},
	}
	svc := services.NewMessageService(msgRepo, convRepo, blockRepo)

	err := svc.DeleteMessage(context.Background(), 1, 10, 1)
	if !errors.Is(err, services.ErrUnauthorizedDelete) {
		t.Fatalf("expected ErrUnauthorizedDelete, got: %v", err)
	}
}

func TestMessageService_DeleteMessage_Success(t *testing.T) {
	blockRepo := &mockBlockRepository{
		getOrCreateAccountByUserIDFn: func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100, UserId: &userID}, nil
		},
	}
	convRepo := &mockConversationRepository{
		isParticipantFn: func(ctx context.Context, conversationId int64, accountId int64) (bool, error) {
			return true, nil
		},
	}
	deleted := false
	msgRepo := &mockMessageRepository{
		getMessageByIDFn: func(ctx context.Context, messageId int64) (*domain.Message, error) {
			return &domain.Message{
				MessageId:       messageId,
				ConversationId:  10,
				SenderAccountId: 100, // Same sender
			}, nil
		},
		softDeleteMessageFn: func(ctx context.Context, messageId int64, senderAccountId int64) error {
			deleted = true
			return nil
		},
	}
	svc := services.NewMessageService(msgRepo, convRepo, blockRepo)

	err := svc.DeleteMessage(context.Background(), 1, 10, 1)
	if err != nil {
		t.Fatalf("expected nil error, got: %v", err)
	}
	if !deleted {
		t.Errorf("expected soft delete to be called")
	}
}
