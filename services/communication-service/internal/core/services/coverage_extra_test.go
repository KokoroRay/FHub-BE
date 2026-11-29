package services_test

import (
	"context"
	"errors"
	"testing"

	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/internal/core/services"
	"github.com/stretchr/testify/assert"
	"github.com/stretchr/testify/mock"
	"github.com/stretchr/testify/require"
)

func TestConversationService_DeleteAndClearAll(t *testing.T) {
	ctx := context.Background()

	bRepo := &mockBlockRepository{
		getOrCreateAccountByUserIDFn: func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
			if userID == 999 {
				return nil, errors.New("acc err")
			}
			return &domain.CommunicationAccount{CommunicationAccountId: 10, UserId: &userID}, nil
		},
	}
	cRepo := &mockConversationRepository{
		deleteConversationForAccountFn:    func(ctx context.Context, convID, accID int64) error { return nil },
		clearAllConversationsForAccountFn: func(ctx context.Context, accID int64) error { return nil },
	}
	svc := services.NewConversationService(cRepo, bRepo)

	assert.NoError(t, svc.DeleteConversation(ctx, 1, 5))
	assert.Error(t, svc.DeleteConversation(ctx, 999, 5))
	assert.NoError(t, svc.ClearAllConversations(ctx, 1))
	assert.Error(t, svc.ClearAllConversations(ctx, 999))
}

func TestNotificationService_CreateNotification_Branches(t *testing.T) {
	ctx := context.Background()

	// 1. Account resolution error
	repo1 := new(MockNotificationRepository)
	repo1.On("GetOrCreateAccountByUserID", ctx, int64(1)).Return(nil, errors.New("db err"))
	svc1 := services.NewNotificationService(repo1)
	_, err := svc1.CreateNotification(ctx, ports.CreateNotificationRequest{RecipientUserID: 1, Title: "T", Message: "M"})
	assert.Error(t, err)

	// 2. Repo create error
	repo2 := new(MockNotificationRepository)
	repo2.On("GetOrCreateAccountByUserID", ctx, int64(2)).Return(&domain.CommunicationAccount{CommunicationAccountId: 20}, nil)
	repo2.On("CreateNotification", ctx, mock.AnythingOfType("*domain.Notification")).Return(errors.New("insert err"))
	svc2 := services.NewNotificationService(repo2)
	_, err = svc2.CreateNotification(ctx, ports.CreateNotificationRequest{RecipientUserID: 2, Title: "T", Message: "M"})
	assert.Error(t, err)

	// 3. Success with default type + TargetType + TargetID
	repo3 := new(MockNotificationRepository)
	repo3.On("GetOrCreateAccountByUserID", ctx, int64(3)).Return(&domain.CommunicationAccount{CommunicationAccountId: 30}, nil)
	repo3.On("CreateNotification", ctx, mock.AnythingOfType("*domain.Notification")).Return(nil)
	svc3 := services.NewNotificationService(repo3)
	n, err := svc3.CreateNotification(ctx, ports.CreateNotificationRequest{
		RecipientUserID: 3,
		Title:           "New Answer",
		Message:         "Someone answered your question",
		TargetType:      "QUESTION",
		TargetID:        88,
		ActionURL:       "/questions/88",
	})
	require.NoError(t, err)
	assert.Equal(t, "SYSTEM", n.NotificationType)
	require.NotNil(t, n.TargetType)
	assert.Equal(t, "QUESTION", *n.TargetType)
	require.NotNil(t, n.TargetId)
	assert.Equal(t, int64(88), *n.TargetId)
}
