package repositories

import (
	"context"
	"errors"
	"time"

	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"gorm.io/gorm"
)

// notificationRepository triển khai thao tác cơ sở dữ liệu cho thông báo qua GORM.
type notificationRepository struct {
	db *gorm.DB
}

// NewNotificationRepository khởi tạo repository cho Notification với dependency injection của gorm.DB.
func NewNotificationRepository(db *gorm.DB) ports.INotificationRepository {
	return &notificationRepository{db: db}
}

// GetAccountByUserID tìm CommunicationAccount theo UserId.
func (r *notificationRepository) GetAccountByUserID(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
	var account domain.CommunicationAccount
	err := r.db.WithContext(ctx).
		Where("\"UserId\" = ?", userID).
		Where("\"IsActive\" = ?", true).
		First(&account).Error
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, gorm.ErrRecordNotFound
		}
		return nil, err
	}
	return &account, nil
}

// ListNotifications trả về danh sách thông báo có phân trang, lọc theo isRead và type.
func (r *notificationRepository) ListNotifications(ctx context.Context, filter ports.NotificationFilter) ([]*domain.Notification, int64, error) {
	// Chuẩn hoá tham số phân trang để tránh lỗi offset âm hoặc size quá lớn
	if filter.PageNumber < 1 {
		filter.PageNumber = 1
	}
	if filter.PageSize < 1 || filter.PageSize > 100 {
		filter.PageSize = 20
	}
	offset := (filter.PageNumber - 1) * filter.PageSize

	query := r.db.WithContext(ctx).
		Model(&domain.Notification{}).
		Where("\"RecipientAccountId\" = ?", filter.AccountID)

	// Lọc tuỳ chọn theo trạng thái đã đọc
	if filter.IsRead != nil {
		query = query.Where("\"IsRead\" = ?", *filter.IsRead)
	}

	// Lọc tuỳ chọn theo loại thông báo
	if filter.Type != "" {
		query = query.Where("\"NotificationType\" = ?", filter.Type)
	}

	// Chỉ lấy thông báo chưa hết hạn
	now := time.Now()
	query = query.Where("\"ExpiresAt\" IS NULL OR \"ExpiresAt\" > ?", now)

	var total int64
	if err := query.Count(&total).Error; err != nil {
		return nil, 0, err
	}

	var notifications []*domain.Notification
	err := query.
		Order("\"CreatedAt\" DESC").
		Limit(filter.PageSize).
		Offset(offset).
		Find(&notifications).Error
	if err != nil {
		return nil, 0, err
	}

	return notifications, total, nil
}

// GetNotificationByID lấy một thông báo theo ID.
func (r *notificationRepository) GetNotificationByID(ctx context.Context, notificationID int64) (*domain.Notification, error) {
	var n domain.Notification
	err := r.db.WithContext(ctx).
		Where("\"NotificationId\" = ?", notificationID).
		First(&n).Error
	if err != nil {
		return nil, err
	}
	return &n, nil
}

// MarkAsRead đánh dấu một thông báo là đã đọc, chỉ khi nó thuộc về accountID.
// Sử dụng điều kiện WHERE kép để phòng IDOR.
func (r *notificationRepository) MarkAsRead(ctx context.Context, notificationID int64, accountID int64) error {
	now := time.Now()
	result := r.db.WithContext(ctx).
		Model(&domain.Notification{}).
		Where("\"NotificationId\" = ? AND \"RecipientAccountId\" = ? AND (\"ExpiresAt\" IS NULL OR \"ExpiresAt\" > ?)", notificationID, accountID, now).
		Updates(map[string]interface{}{
			"IsRead": true,
			"ReadAt": now,
		})
	if result.Error != nil {
		return result.Error
	}
	// RowsAffected = 0 tức là không tìm thấy record phù hợp (IDOR hoặc đã bị xoá)
	if result.RowsAffected == 0 {
		return gorm.ErrRecordNotFound
	}
	return nil
}

// MarkAllAsRead đánh dấu tất cả thông báo chưa đọc của account là đã đọc.
func (r *notificationRepository) MarkAllAsRead(ctx context.Context, accountID int64) (int64, error) {
	now := time.Now()
	result := r.db.WithContext(ctx).
		Model(&domain.Notification{}).
		Where("\"RecipientAccountId\" = ? AND \"IsRead\" = ?", accountID, false).
		Updates(map[string]interface{}{
			"IsRead": true,
			"ReadAt": now,
		})
	if result.Error != nil {
		return 0, result.Error
	}
	return result.RowsAffected, nil
}

// DeleteNotification xoá một thông báo theo ID, chỉ khi nó thuộc về accountID.
// Caller phải kiểm tra IsMandatory trước khi gọi hàm này.
func (r *notificationRepository) DeleteNotification(ctx context.Context, notificationID int64, accountID int64) error {
	now := time.Now()
	result := r.db.WithContext(ctx).
		Where("\"NotificationId\" = ? AND \"RecipientAccountId\" = ? AND (\"ExpiresAt\" IS NULL OR \"ExpiresAt\" > ?)", notificationID, accountID, now).
		Delete(&domain.Notification{})
	if result.Error != nil {
		return result.Error
	}
	if result.RowsAffected == 0 {
		return gorm.ErrRecordNotFound
	}
	return nil
}

// CountUnread đếm số thông báo chưa đọc của một account, dùng cho badge/unread indicator.
func (r *notificationRepository) CountUnread(ctx context.Context, accountID int64) (int64, error) {
	var count int64
	now := time.Now()
	err := r.db.WithContext(ctx).
		Model(&domain.Notification{}).
		Where("\"RecipientAccountId\" = ? AND \"IsRead\" = ? AND (\"ExpiresAt\" IS NULL OR \"ExpiresAt\" > ?)", accountID, false, now).
		Count(&count).Error
	return count, err
}

// GetOrCreateAccountByUserID tìm hoặc tự động khởi tạo CommunicationAccount cho người dùng.
func (r *notificationRepository) GetOrCreateAccountByUserID(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
	acc, err := r.GetAccountByUserID(ctx, userID)
	if err == nil && acc != nil {
		return acc, nil
	}
	userIdPtr := userID
	newAcc := domain.CommunicationAccount{
		UserId:    &userIdPtr,
		IsActive:  true,
		CreatedAt: time.Now(),
		UpdatedAt: time.Now(),
	}
	if err := r.db.WithContext(ctx).Create(&newAcc).Error; err != nil {
		return nil, err
	}
	return &newAcc, nil
}

// CreateNotification lưu mới một bản ghi thông báo vào cơ sở dữ liệu.
func (r *notificationRepository) CreateNotification(ctx context.Context, notif *domain.Notification) error {
	return r.db.WithContext(ctx).Create(notif).Error
}
