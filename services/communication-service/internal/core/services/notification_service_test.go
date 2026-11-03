package services_test

import (
	"context"
	"errors"
	"testing"
	"time"

	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/internal/core/services"
	"github.com/stretchr/testify/assert"
	"github.com/stretchr/testify/mock"
	"gorm.io/gorm"
)

// ─────────────────────────────────────────────────────────────────────────────
// Mock Repository
// ─────────────────────────────────────────────────────────────────────────────

type MockNotificationRepository struct {
	mock.Mock
}

func (m *MockNotificationRepository) GetAccountByUserID(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
	args := m.Called(ctx, userID)
	if acc := args.Get(0); acc != nil {
		return acc.(*domain.CommunicationAccount), args.Error(1)
	}
	return nil, args.Error(1)
}

func (m *MockNotificationRepository) ListNotifications(ctx context.Context, filter ports.NotificationFilter) ([]*domain.Notification, int64, error) {
	args := m.Called(ctx, filter)
	if items := args.Get(0); items != nil {
		return items.([]*domain.Notification), args.Get(1).(int64), args.Error(2)
	}
	return nil, args.Get(1).(int64), args.Error(2)
}

func (m *MockNotificationRepository) GetNotificationByID(ctx context.Context, notificationID int64) (*domain.Notification, error) {
	args := m.Called(ctx, notificationID)
	if n := args.Get(0); n != nil {
		return n.(*domain.Notification), args.Error(1)
	}
	return nil, args.Error(1)
}

func (m *MockNotificationRepository) MarkAsRead(ctx context.Context, notificationID int64, accountID int64) error {
	args := m.Called(ctx, notificationID, accountID)
	return args.Error(0)
}

func (m *MockNotificationRepository) MarkAllAsRead(ctx context.Context, accountID int64) (int64, error) {
	args := m.Called(ctx, accountID)
	return args.Get(0).(int64), args.Error(1)
}


func (m *MockNotificationRepository) GetOrCreateAccountByUserID(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
	args := m.Called(ctx, userID)
	if acc := args.Get(0); acc != nil {
		return acc.(*domain.CommunicationAccount), args.Error(1)
	}
	return nil, args.Error(1)
}

func (m *MockNotificationRepository) CreateNotification(ctx context.Context, notif *domain.Notification) error {
	args := m.Called(ctx, notif)
	return args.Error(0)
}

func (m *MockNotificationRepository) DeleteNotification(ctx context.Context, notificationID int64, accountID int64) error {
	args := m.Called(ctx, notificationID, accountID)
	return args.Error(0)
}

func (m *MockNotificationRepository) CountUnread(ctx context.Context, accountID int64) (int64, error) {
	args := m.Called(ctx, accountID)
	return args.Get(0).(int64), args.Error(1)
}

// ─────────────────────────────────────────────────────────────────────────────
// Test Fixtures
// ─────────────────────────────────────────────────────────────────────────────

var (
	testUserID    int64 = 42
	testAccountID int64 = 100

	testAccount = &domain.CommunicationAccount{
		CommunicationAccountId: testAccountID,
		UserId:                 &testUserID,
		IsActive:               true,
	}

	now      = time.Now()
	notifID1 int64 = 1
	notifID2 int64 = 2

	normalNotif = &domain.Notification{
		NotificationId:     notifID1,
		RecipientAccountId: testAccountID,
		NotificationType:   "SYSTEM",
		Title:              "Test Notification",
		Body:               "Hello!",
		IsMandatory:        false,
		IsRead:             false,
		CreatedAt:          now,
	}

	mandatoryNotif = &domain.Notification{
		NotificationId:     notifID2,
		RecipientAccountId: testAccountID,
		NotificationType:   "MANDATORY",
		Title:              "Policy Update",
		Body:               "You must read this.",
		IsMandatory:        true,
		IsRead:             false,
		CreatedAt:          now,
	}
)

// ─────────────────────────────────────────────────────────────────────────────
// GetNotifications Tests
// ─────────────────────────────────────────────────────────────────────────────

func TestGetNotifications_Success(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	filter := ports.NotificationFilter{PageNumber: 1, PageSize: 20}
	expectedFilter := ports.NotificationFilter{AccountID: testAccountID, PageNumber: 1, PageSize: 20}

	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(testAccount, nil)
	mockRepo.On("ListNotifications", ctx, expectedFilter).Return([]*domain.Notification{normalNotif}, int64(1), nil)
	mockRepo.On("CountUnread", ctx, testAccountID).Return(int64(1), nil)

	result, err := svc.GetNotifications(ctx, testUserID, filter)

	assert.NoError(t, err)
	assert.NotNil(t, result)
	assert.Equal(t, int64(1), result.TotalCount)
	assert.Equal(t, int64(1), result.UnreadCount)
	assert.Len(t, result.Items, 1)
	mockRepo.AssertExpectations(t)
}

func TestGetNotifications_FilterByIsRead(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	isRead := false
	filter := ports.NotificationFilter{IsRead: &isRead, PageNumber: 1, PageSize: 10}
	expectedFilter := ports.NotificationFilter{AccountID: testAccountID, IsRead: &isRead, PageNumber: 1, PageSize: 10}

	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(testAccount, nil)
	mockRepo.On("ListNotifications", ctx, expectedFilter).Return([]*domain.Notification{normalNotif}, int64(1), nil)
	mockRepo.On("CountUnread", ctx, testAccountID).Return(int64(1), nil)

	result, err := svc.GetNotifications(ctx, testUserID, filter)

	assert.NoError(t, err)
	assert.Len(t, result.Items, 1)
	mockRepo.AssertExpectations(t)
}

func TestGetNotifications_AccountNotFound(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(nil, gorm.ErrRecordNotFound)

	result, err := svc.GetNotifications(ctx, testUserID, ports.NotificationFilter{})

	assert.Nil(t, result)
	assert.ErrorIs(t, err, services.ErrAccountNotFound)
	mockRepo.AssertExpectations(t)
}

func TestGetNotifications_DBError(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	dbErr := errors.New("connection refused")
	filter := ports.NotificationFilter{PageNumber: 1, PageSize: 20}
	expectedFilter := ports.NotificationFilter{AccountID: testAccountID, PageNumber: 1, PageSize: 20}

	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(testAccount, nil)
	mockRepo.On("ListNotifications", ctx, expectedFilter).Return(nil, int64(0), dbErr)
	mockRepo.On("CountUnread", ctx, testAccountID).Return(int64(0), nil).Maybe()

	result, err := svc.GetNotifications(ctx, testUserID, filter)

	assert.Nil(t, result)
	assert.Error(t, err)
	assert.Contains(t, err.Error(), "listing notifications")
	mockRepo.AssertExpectations(t)
}

func TestGetNotifications_CountUnreadFailsGracefully(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	filter := ports.NotificationFilter{PageNumber: 1, PageSize: 20}
	expectedFilter := ports.NotificationFilter{AccountID: testAccountID, PageNumber: 1, PageSize: 20}

	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(testAccount, nil)
	mockRepo.On("ListNotifications", ctx, expectedFilter).Return([]*domain.Notification{normalNotif}, int64(1), nil)
	// CountUnread lỗi – kết quả vẫn phải trả về, unread_count = 0
	mockRepo.On("CountUnread", ctx, testAccountID).Return(int64(0), errors.New("db timeout"))

	result, err := svc.GetNotifications(ctx, testUserID, filter)

	assert.NoError(t, err)
	assert.NotNil(t, result)
	assert.Equal(t, int64(0), result.UnreadCount) // fallback về 0
	mockRepo.AssertExpectations(t)
}

// ─────────────────────────────────────────────────────────────────────────────
// MarkNotificationRead Tests
// ─────────────────────────────────────────────────────────────────────────────

func TestMarkNotificationRead_Success(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(testAccount, nil)
	mockRepo.On("MarkAsRead", ctx, notifID1, testAccountID).Return(nil)

	err := svc.MarkNotificationRead(ctx, testUserID, notifID1)

	assert.NoError(t, err)
	mockRepo.AssertExpectations(t)
}

func TestMarkNotificationRead_AccountNotFound(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(nil, gorm.ErrRecordNotFound)

	err := svc.MarkNotificationRead(ctx, testUserID, notifID1)

	assert.ErrorIs(t, err, services.ErrAccountNotFound)
	mockRepo.AssertExpectations(t)
}

func TestMarkNotificationRead_NotFound_IDOR(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	// Giả lập: thông báo không thuộc về user này (IDOR) → repo trả về ErrRecordNotFound
	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(testAccount, nil)
	mockRepo.On("MarkAsRead", ctx, notifID1, testAccountID).Return(gorm.ErrRecordNotFound)

	err := svc.MarkNotificationRead(ctx, testUserID, notifID1)

	assert.ErrorIs(t, err, services.ErrNotificationNotFound)
	mockRepo.AssertExpectations(t)
}

func TestMarkNotificationRead_DBError(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	dbErr := errors.New("deadlock detected")
	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(testAccount, nil)
	mockRepo.On("MarkAsRead", ctx, notifID1, testAccountID).Return(dbErr)

	err := svc.MarkNotificationRead(ctx, testUserID, notifID1)

	assert.Error(t, err)
	assert.Contains(t, err.Error(), "marking notification as read")
	mockRepo.AssertExpectations(t)
}

// ─────────────────────────────────────────────────────────────────────────────
// MarkAllNotificationsRead Tests
// ─────────────────────────────────────────────────────────────────────────────

func TestMarkAllNotificationsRead_Success(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(testAccount, nil)
	mockRepo.On("MarkAllAsRead", ctx, testAccountID).Return(int64(5), nil)

	updated, err := svc.MarkAllNotificationsRead(ctx, testUserID)

	assert.NoError(t, err)
	assert.Equal(t, int64(5), updated)
	mockRepo.AssertExpectations(t)
}

func TestMarkAllNotificationsRead_NoUnread(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	// Không có thông báo chưa đọc → updated = 0, không lỗi
	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(testAccount, nil)
	mockRepo.On("MarkAllAsRead", ctx, testAccountID).Return(int64(0), nil)

	updated, err := svc.MarkAllNotificationsRead(ctx, testUserID)

	assert.NoError(t, err)
	assert.Equal(t, int64(0), updated)
	mockRepo.AssertExpectations(t)
}

func TestMarkAllNotificationsRead_AccountNotFound(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(nil, gorm.ErrRecordNotFound)

	_, err := svc.MarkAllNotificationsRead(ctx, testUserID)

	assert.ErrorIs(t, err, services.ErrAccountNotFound)
	mockRepo.AssertExpectations(t)
}

func TestMarkAllNotificationsRead_DBError(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(testAccount, nil)
	mockRepo.On("MarkAllAsRead", ctx, testAccountID).Return(int64(0), errors.New("db timeout"))

	_, err := svc.MarkAllNotificationsRead(ctx, testUserID)

	assert.Error(t, err)
	assert.Contains(t, err.Error(), "marking all notifications as read")
	mockRepo.AssertExpectations(t)
}

// ─────────────────────────────────────────────────────────────────────────────
// DeleteNotification Tests
// ─────────────────────────────────────────────────────────────────────────────

func TestDeleteNotification_Success(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(testAccount, nil)
	mockRepo.On("GetNotificationByID", ctx, notifID1).Return(normalNotif, nil)
	mockRepo.On("DeleteNotification", ctx, notifID1, testAccountID).Return(nil)

	err := svc.DeleteNotification(ctx, testUserID, notifID1)

	assert.NoError(t, err)
	mockRepo.AssertExpectations(t)
}

func TestDeleteNotification_MandatoryBlocked(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	// Thông báo bắt buộc → phải bị từ chối
	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(testAccount, nil)
	mockRepo.On("GetNotificationByID", ctx, notifID2).Return(mandatoryNotif, nil)

	err := svc.DeleteNotification(ctx, testUserID, notifID2)

	assert.ErrorIs(t, err, services.ErrMandatoryNotification)
	// DeleteNotification của repo KHÔNG được gọi
	mockRepo.AssertNotCalled(t, "DeleteNotification", mock.Anything, mock.Anything, mock.Anything)
	mockRepo.AssertExpectations(t)
}

func TestDeleteNotification_NotFound(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(testAccount, nil)
	mockRepo.On("GetNotificationByID", ctx, notifID1).Return(nil, gorm.ErrRecordNotFound)

	err := svc.DeleteNotification(ctx, testUserID, notifID1)

	assert.ErrorIs(t, err, services.ErrNotificationNotFound)
	mockRepo.AssertExpectations(t)
}

func TestDeleteNotification_IDOR_OtherUser(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	// Thông báo thuộc về account khác
	otherAccountID := int64(999)
	notifOfOther := &domain.Notification{
		NotificationId:     notifID1,
		RecipientAccountId: otherAccountID, // không phải testAccountID
		IsMandatory:        false,
	}

	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(testAccount, nil)
	mockRepo.On("GetNotificationByID", ctx, notifID1).Return(notifOfOther, nil)

	err := svc.DeleteNotification(ctx, testUserID, notifID1)

	// Phải trả về NotFound thay vì Forbidden để không lộ sự tồn tại của record
	assert.ErrorIs(t, err, services.ErrNotificationNotFound)
	mockRepo.AssertNotCalled(t, "DeleteNotification", mock.Anything, mock.Anything, mock.Anything)
	mockRepo.AssertExpectations(t)
}

func TestDeleteNotification_AccountNotFound(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(nil, gorm.ErrRecordNotFound)

	err := svc.DeleteNotification(ctx, testUserID, notifID1)

	assert.ErrorIs(t, err, services.ErrAccountNotFound)
	mockRepo.AssertExpectations(t)
}

func TestDeleteNotification_DBError(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	dbErr := errors.New("connection reset")
	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(testAccount, nil)
	mockRepo.On("GetNotificationByID", ctx, notifID1).Return(normalNotif, nil)
	mockRepo.On("DeleteNotification", ctx, notifID1, testAccountID).Return(dbErr)

	err := svc.DeleteNotification(ctx, testUserID, notifID1)

	assert.Error(t, err)
	assert.Contains(t, err.Error(), "deleting notification")
	mockRepo.AssertExpectations(t)
}

func TestDeleteNotification_RepoRecordNotFound(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	// GetNotificationByID thấy record, nhưng DeleteNotification không xoá được (race condition)
	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(testAccount, nil)
	mockRepo.On("GetNotificationByID", ctx, notifID1).Return(normalNotif, nil)
	mockRepo.On("DeleteNotification", ctx, notifID1, testAccountID).Return(gorm.ErrRecordNotFound)

	err := svc.DeleteNotification(ctx, testUserID, notifID1)

	assert.ErrorIs(t, err, services.ErrNotificationNotFound)
	mockRepo.AssertExpectations(t)
}

// ─────────────────────────────────────────────────────────────────────────────
// resolveAccount edge cases
// ─────────────────────────────────────────────────────────────────────────────

func TestResolveAccount_UnexpectedDBError(t *testing.T) {
	mockRepo := new(MockNotificationRepository)
	svc := services.NewNotificationService(mockRepo)
	ctx := context.Background()

	dbErr := errors.New("ssl handshake failed")
	mockRepo.On("GetAccountByUserID", ctx, testUserID).Return(nil, dbErr)

	err := svc.MarkNotificationRead(ctx, testUserID, notifID1)

	// Không phải ErrAccountNotFound, phải wrap lỗi DB gốc
	assert.Error(t, err)
	assert.NotErrorIs(t, err, services.ErrAccountNotFound)
	assert.Contains(t, err.Error(), "resolving communication account")
	mockRepo.AssertExpectations(t)
}
