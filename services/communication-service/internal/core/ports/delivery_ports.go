package ports

import (
	"context"

	"github.com/fhub/communication-service/internal/core/domain"
)

// IDeliveryRepository định nghĩa các giao thức giao tiếp với Database cho Notification Delivery
type IDeliveryRepository interface {
	// FetchPendingDeliveriesWithLock lấy một số lượng (batchSize) deliveries đang chờ xử lý.
	// Sử dụng cơ chế khóa dòng (FOR UPDATE SKIP LOCKED) để an toàn trong môi trường chạy song song.
	FetchPendingDeliveriesWithLock(ctx context.Context, batchSize int) ([]*domain.NotificationDelivery, error)

	// UpdateDeliveryStatus cập nhật trạng thái gửi và lịch sử thử lại của một delivery
	UpdateDeliveryStatus(ctx context.Context, delivery *domain.NotificationDelivery) error

	// GetAccountPreferences lấy cài đặt nhận thông báo của một người dùng
	GetAccountPreferences(ctx context.Context, accountId int64) (*domain.CommunicationAccount, error)
}

// IDeliveryService định nghĩa các nghiệp vụ (business logic) liên quan đến gửi thông báo
type IDeliveryService interface {
	// ProcessPendingDeliveries xử lý gửi thông báo (giả lập push/email) theo từng lô
	ProcessPendingDeliveries(ctx context.Context, batchSize int) (int, error)
}
