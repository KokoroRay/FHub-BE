package services_test

import (
	"context"
	"testing"
	"time"

	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/services"
	"github.com/stretchr/testify/assert"
	"github.com/stretchr/testify/mock"
)

// MockDeliveryRepository là mock implementation của IDeliveryRepository
type MockDeliveryRepository struct {
	mock.Mock
}

func (m *MockDeliveryRepository) FetchPendingDeliveriesWithLock(ctx context.Context, batchSize int) ([]*domain.NotificationDelivery, error) {
	args := m.Called(ctx, batchSize)
	return args.Get(0).([]*domain.NotificationDelivery), args.Error(1)
}

func (m *MockDeliveryRepository) UpdateDeliveryStatus(ctx context.Context, delivery *domain.NotificationDelivery) error {
	args := m.Called(ctx, delivery)
	return args.Error(0)
}

func (m *MockDeliveryRepository) GetAccountPreferences(ctx context.Context, accountId int64) (*domain.CommunicationAccount, error) {
	args := m.Called(ctx, accountId)
	if acc := args.Get(0); acc != nil {
		return acc.(*domain.CommunicationAccount), args.Error(1)
	}
	return nil, args.Error(1)
}

func TestProcessPendingDeliveries_Success(t *testing.T) {
	mockRepo := new(MockDeliveryRepository)
	svc := services.NewDeliveryService(mockRepo)

	// Giả lập 1 notification delivery đang PENDING qua EMAIL
	now := time.Now()
	mockDeliveries := []*domain.NotificationDelivery{
		{
			NotificationDeliveryId: 1,
			Channel:                "EMAIL",
			DeliveryStatus:         "PENDING",
			Notification: &domain.Notification{
				NotificationId:     1,
				RecipientAccountId: 100,
			},
			CreatedAt: now,
		},
	}

	// Giả lập Account có bật nhận Email
	mockAccount := &domain.CommunicationAccount{
		CommunicationAccountId:    100,
		EmailNotificationsEnabled: true,
	}

	mockRepo.On("FetchPendingDeliveriesWithLock", mock.Anything, 100).Return(mockDeliveries, nil)
	mockRepo.On("GetAccountPreferences", mock.Anything, int64(100)).Return(mockAccount, nil)
	mockRepo.On("UpdateDeliveryStatus", mock.Anything, mock.AnythingOfType("*domain.NotificationDelivery")).Return(nil).Run(func(args mock.Arguments) {
		delivery := args.Get(1).(*domain.NotificationDelivery)
		assert.Equal(t, "SENT", delivery.DeliveryStatus)
		assert.Equal(t, 1, delivery.AttemptCount)
		assert.NotNil(t, delivery.SentAt)
		assert.NotNil(t, delivery.ProviderMessageId)
	})

	// Thực thi Business Logic
	processed, err := svc.ProcessPendingDeliveries(context.Background(), 100)

	// Kiểm tra kết quả
	assert.NoError(t, err)
	assert.Equal(t, 1, processed)
	mockRepo.AssertExpectations(t)
}

func TestProcessPendingDeliveries_UserDisabledNotification(t *testing.T) {
	mockRepo := new(MockDeliveryRepository)
	svc := services.NewDeliveryService(mockRepo)

	// Giả lập 1 notification delivery qua EMAIL
	mockDeliveries := []*domain.NotificationDelivery{
		{
			NotificationDeliveryId: 2,
			Channel:                "EMAIL",
			DeliveryStatus:         "PENDING",
			Notification: &domain.Notification{
				NotificationId:     2,
				RecipientAccountId: 101,
			},
		},
	}

	// Giả lập Account TẮT nhận Email
	mockAccount := &domain.CommunicationAccount{
		CommunicationAccountId:    101,
		EmailNotificationsEnabled: false,
	}

	mockRepo.On("FetchPendingDeliveriesWithLock", mock.Anything, 100).Return(mockDeliveries, nil)
	mockRepo.On("GetAccountPreferences", mock.Anything, int64(101)).Return(mockAccount, nil)
	mockRepo.On("UpdateDeliveryStatus", mock.Anything, mock.AnythingOfType("*domain.NotificationDelivery")).Return(nil).Run(func(args mock.Arguments) {
		delivery := args.Get(1).(*domain.NotificationDelivery)
		assert.Equal(t, "FAILED", delivery.DeliveryStatus)
		assert.Equal(t, 1, delivery.AttemptCount)
		assert.NotNil(t, delivery.FailedAt)
		assert.NotNil(t, delivery.FailureReason)
		assert.Equal(t, "User disabled email notifications", *delivery.FailureReason)
	})

	processed, err := svc.ProcessPendingDeliveries(context.Background(), 100)

	assert.NoError(t, err)
	assert.Equal(t, 1, processed)
	mockRepo.AssertExpectations(t)
}
