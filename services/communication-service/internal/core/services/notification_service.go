package services

import (
	"context"
	"errors"
	"fmt"

	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/internal/adapters/websocket"
	"github.com/fhub/communication-service/internal/core/domain"
	"time"
	"github.com/fhub/communication-service/pkg/logger"
	"gorm.io/gorm"
)

// Sentinel errors – cho phép handler dịch thành HTTP status code chính xác.
var (
	// ErrNotificationNotFound trả về khi không tìm thấy thông báo hoặc không thuộc về user.
	ErrNotificationNotFound = errors.New("notification not found")

	// ErrMandatoryNotification trả về khi cố xoá thông báo bắt buộc.
	ErrMandatoryNotification = errors.New("mandatory notification cannot be deleted")

	// ErrAccountNotFound trả về khi UserId chưa có CommunicationAccount.
	ErrAccountNotFound = errors.New("communication account not found for user")
)

// notificationService triển khai nghiệp vụ quản lý thông báo cá nhân của người dùng.
type notificationService struct {
	repo ports.INotificationRepository
}

// NewNotificationService khởi tạo service với dependency injection.
func NewNotificationService(repo ports.INotificationRepository) ports.INotificationService {
	return &notificationService{repo: repo}
}

// resolveAccount tra cứu CommunicationAccount từ UserId.
// Đây là bước đầu tiên của mọi nghiệp vụ để đảm bảo user hợp lệ.
func (s *notificationService) resolveAccount(ctx context.Context, userID int64) (int64, error) {
	acc, err := s.repo.GetAccountByUserID(ctx, userID)
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return 0, ErrAccountNotFound
		}
		return 0, fmt.Errorf("resolving communication account: %w", err)
	}
	return acc.CommunicationAccountId, nil
}

// ─────────────────────────────────────────────────────────────────────────────
// Xem danh sách thông báo
// ─────────────────────────────────────────────────────────────────────────────

// GetNotifications trả về danh sách thông báo phân trang kèm số lượng chưa đọc của người dùng.
func (s *notificationService) GetNotifications(ctx context.Context, userID int64, filter ports.NotificationFilter) (*ports.NotificationListResult, error) {
	accountID, err := s.resolveAccount(ctx, userID)
	if err != nil {
		return nil, err
	}

	// Gắn accountID vào filter sau khi đã xác minh user
	filter.AccountID = accountID

	notifications, total, err := s.repo.ListNotifications(ctx, filter)
	if err != nil {
		logger.Error(fmt.Sprintf("ListNotifications failed | userID: %d | err: %v", userID, err))
		return nil, fmt.Errorf("listing notifications: %w", err)
	}

	unread, err := s.repo.CountUnread(ctx, accountID)
	if err != nil {
		// Không làm thất bại toàn bộ request, chỉ log cảnh báo
		logger.Warn(fmt.Sprintf("CountUnread failed | accountID: %d | err: %v", accountID, err))
		unread = 0
	}

	return &ports.NotificationListResult{
		Items:       notifications,
		TotalCount:  total,
		PageNumber:  filter.PageNumber,
		PageSize:    filter.PageSize,
		UnreadCount: unread,
	}, nil
}

// ─────────────────────────────────────────────────────────────────────────────
// Đánh dấu đã đọc một thông báo
// ─────────────────────────────────────────────────────────────────────────────

// MarkNotificationRead đánh dấu một thông báo thuộc về người dùng là đã đọc.
func (s *notificationService) MarkNotificationRead(ctx context.Context, userID int64, notificationID int64) error {
	accountID, err := s.resolveAccount(ctx, userID)
	if err != nil {
		return err
	}

	// Repository tự xử lý IDOR guard (WHERE accountID kép)
	if err := s.repo.MarkAsRead(ctx, notificationID, accountID); err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return ErrNotificationNotFound
		}
		logger.Error(fmt.Sprintf("MarkAsRead failed | userID: %d | notificationID: %d | err: %v", userID, notificationID, err))
		return fmt.Errorf("marking notification as read: %w", err)
	}

	logger.Info(fmt.Sprintf("Notification marked as read | userID: %d | notificationID: %d", userID, notificationID))
	return nil
}

// ─────────────────────────────────────────────────────────────────────────────
// Đánh dấu đã đọc tất cả thông báo
// ─────────────────────────────────────────────────────────────────────────────

// MarkAllNotificationsRead đánh dấu toàn bộ thông báo chưa đọc của người dùng là đã đọc.
func (s *notificationService) MarkAllNotificationsRead(ctx context.Context, userID int64) (int64, error) {
	accountID, err := s.resolveAccount(ctx, userID)
	if err != nil {
		return 0, err
	}

	updated, err := s.repo.MarkAllAsRead(ctx, accountID)
	if err != nil {
		logger.Error(fmt.Sprintf("MarkAllAsRead failed | userID: %d | accountID: %d | err: %v", userID, accountID, err))
		return 0, fmt.Errorf("marking all notifications as read: %w", err)
	}

	logger.Info(fmt.Sprintf("All notifications marked as read | userID: %d | updated: %d", userID, updated))
	return updated, nil
}

// ─────────────────────────────────────────────────────────────────────────────
// Xóa thông báo
// ─────────────────────────────────────────────────────────────────────────────

// DeleteNotification kiểm tra quyền sở hữu, kiểm tra IsMandatory và xóa thông báo.
func (s *notificationService) DeleteNotification(ctx context.Context, userID int64, notificationID int64) error {
	accountID, err := s.resolveAccount(ctx, userID)
	if err != nil {
		return err
	}

	// Bước 1: Lấy chi tiết thông báo để kiểm tra IsMandatory và quyền sở hữu
	n, err := s.repo.GetNotificationByID(ctx, notificationID)
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return ErrNotificationNotFound
		}
		logger.Error(fmt.Sprintf("GetNotificationByID failed | userID: %d | notificationID: %d | err: %v", userID, notificationID, err))
		return fmt.Errorf("fetching notification: %w", err)
	}

	// Bước 2: Kiểm tra quyền sở hữu (IDOR guard tầng service)
	if n.RecipientAccountId != accountID {
		// Trả về ErrNotificationNotFound thay vì 403 để không lộ thông tin tồn tại của record
		return ErrNotificationNotFound
	}

	// Bước 3: Từ chối xoá thông báo bắt buộc
	if n.IsMandatory {
		return ErrMandatoryNotification
	}

	// Bước 4: Thực hiện xoá
	if err := s.repo.DeleteNotification(ctx, notificationID, accountID); err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return ErrNotificationNotFound
		}
		logger.Error(fmt.Sprintf("DeleteNotification failed | userID: %d | notificationID: %d | err: %v", userID, notificationID, err))
		return fmt.Errorf("deleting notification: %w", err)
	}

	logger.Info(fmt.Sprintf("Notification deleted | userID: %d | notificationID: %d", userID, notificationID))
	return nil
}

// CreateNotification tạo mới thông báo trong cơ sở dữ liệu và đẩy sự kiện thời gian thực qua WebSocket.
func (s *notificationService) CreateNotification(ctx context.Context, req ports.CreateNotificationRequest) (*domain.Notification, error) {
	acc, err := s.repo.GetOrCreateAccountByUserID(ctx, req.RecipientUserID)
	if err != nil {
		return nil, fmt.Errorf("resolving account: %w", err)
	}

	notifType := req.Type
	if notifType == "" {
		notifType = "SYSTEM"
	}

	var targetTypePtr *string
	if req.TargetType != "" {
		targetTypePtr = &req.TargetType
	}
	var targetIdPtr *int64
	if req.TargetID > 0 {
		targetIdPtr = &req.TargetID
	}

	notif := &domain.Notification{
		RecipientAccountId: acc.CommunicationAccountId,
		NotificationType:   notifType,
		Title:              req.Title,
		Body:               req.Message,
		TargetType:         targetTypePtr,
		TargetId:           targetIdPtr,
		IsMandatory:        false,
		IsRead:             false,
		CreatedAt:          time.Now(),
	}

	if err := s.repo.CreateNotification(ctx, notif); err != nil {
		return nil, fmt.Errorf("persisting notification: %w", err)
	}

	// Đẩy sự kiện thông báo mới tới người nhận qua WebSocket Hub
	hub := websocket.GetGlobalHub()
	evt := websocket.NewEvent("NOTIFICATION_NEW", map[string]interface{}{
		"notification_id": notif.NotificationId,
		"recipient_id":    req.RecipientUserID,
		"type":            notifType,
		"title":           req.Title,
		"message":         req.Message,
		"actionUrl":       req.ActionURL,
		"created_at":      notif.CreatedAt,
	})
	hub.BroadcastToUser(req.RecipientUserID, evt)

	return notif, nil
}
