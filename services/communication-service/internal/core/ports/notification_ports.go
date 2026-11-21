package ports

import (
	"context"

	"github.com/fhub/communication-service/internal/core/domain"
)

// ─────────────────────────────────────────────────────────────────────────────
// Repository Port (outbound – DB adapter implements this)
// ─────────────────────────────────────────────────────────────────────────────

// INotificationRepository định nghĩa giao thức giao tiếp với tầng cơ sở dữ liệu
// cho nghiệp vụ quản lý Thông báo (Notification).
type INotificationRepository interface {
	// GetAccountByUserID trả về CommunicationAccount theo UserId (từ Identity service).
	// Dùng để xác minh người dùng đã đăng ký tài khoản giao tiếp chưa và lấy accountId.
	GetAccountByUserID(ctx context.Context, userID int64) (*domain.CommunicationAccount, error)

	// ListNotifications trả về danh sách thông báo phân trang của một account.
	ListNotifications(ctx context.Context, filter NotificationFilter) ([]*domain.Notification, int64, error)

	// GetNotificationByID trả về một thông báo theo ID, kèm RecipientAccountId để kiểm tra quyền.
	GetNotificationByID(ctx context.Context, notificationID int64) (*domain.Notification, error)

	// MarkAsRead đánh dấu một thông báo cụ thể là đã đọc.
	MarkAsRead(ctx context.Context, notificationID int64, accountID int64) error

	// MarkAllAsRead đánh dấu tất cả thông báo chưa đọc của một account là đã đọc.
	MarkAllAsRead(ctx context.Context, accountID int64) (int64, error)

	// DeleteNotification xoá mềm (soft check) một thông báo theo ID.
	// Hàm caller phải đảm bảo đã kiểm tra IsMandatory và quyền sở hữu trước khi gọi.
	DeleteNotification(ctx context.Context, notificationID int64, accountID int64) error

	// CountUnread trả về số thông báo chưa đọc của một account.
	CountUnread(ctx context.Context, accountID int64) (int64, error)
	GetOrCreateAccountByUserID(ctx context.Context, userID int64) (*domain.CommunicationAccount, error)
	CreateNotification(ctx context.Context, notif *domain.Notification) error
}

// ─────────────────────────────────────────────────────────────────────────────
// Service Port (inbound – handler gọi vào đây)
// ─────────────────────────────────────────────────────────────────────────────

// INotificationService định nghĩa các nghiệp vụ liên quan đến Thông báo dành cho Student.
type INotificationService interface {
	// GetNotifications trả về danh sách thông báo có phân trang và bộ lọc.
	GetNotifications(ctx context.Context, userID int64, filter NotificationFilter) (*NotificationListResult, error)

	// MarkNotificationRead đánh dấu một thông báo là đã đọc.
	// Trả về lỗi nếu thông báo không thuộc về người dùng (IDOR guard).
	MarkNotificationRead(ctx context.Context, userID int64, notificationID int64) error

	// MarkAllNotificationsRead đánh dấu tất cả thông báo chưa đọc của người dùng là đã đọc.
	// Trả về số lượng thông báo đã được cập nhật.
	MarkAllNotificationsRead(ctx context.Context, userID int64) (int64, error)

	// DeleteNotification xoá một thông báo.
	// Từ chối nếu thông báo là IsMandatory=true hoặc không thuộc về người dùng.
	DeleteNotification(ctx context.Context, userID int64, notificationID int64) error
	CreateNotification(ctx context.Context, req CreateNotificationRequest) (*domain.Notification, error)
}

// ─────────────────────────────────────────────────────────────────────────────
// Request / Response DTOs dùng chung giữa handler và service
// ─────────────────────────────────────────────────────────────────────────────

// NotificationFilter chứa các tham số lọc và phân trang khi liệt kê thông báo.
type NotificationFilter struct {
	AccountID  int64  // bắt buộc – lọc theo account
	IsRead     *bool  // tuỳ chọn – nil = lấy tất cả, true/false = lọc
	Type       string // tuỳ chọn – lọc theo NotificationType
	PageNumber int    // bắt đầu từ 1
	PageSize   int    // tối đa 100
}

// NotificationListResult kết quả trả về cho danh sách thông báo.
type NotificationListResult struct {
	Items       []*domain.Notification `json:"items"`
	TotalCount  int64                  `json:"total_count"`
	PageNumber  int                    `json:"page_number"`
	PageSize    int                    `json:"page_size"`
	UnreadCount int64                  `json:"unread_count"`
}

// CreateNotificationRequest payload for creating a notification for a user
type CreateNotificationRequest struct {
	RecipientUserID int64  `json:"recipient_user_id"`
	Type            string `json:"type"`
	Title           string `json:"title"`
	Message         string `json:"message"`
	ActionURL       string `json:"action_url,omitempty"`
	TargetType      string `json:"target_type,omitempty"`
	TargetID        int64  `json:"target_id,omitempty"`
}
