package repositories

import (
	"context"

	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"gorm.io/gorm"
	"gorm.io/gorm/clause"
)

// deliveryRepository triển khai thao tác cơ sở dữ liệu cho phân phối thông báo qua GORM.
type deliveryRepository struct {
	db *gorm.DB
}

// NewDeliveryRepository khởi tạo repository với dependency injection của gorm.DB
func NewDeliveryRepository(db *gorm.DB) ports.IDeliveryRepository {
	return &deliveryRepository{db: db}
}

// FetchPendingDeliveriesWithLock lấy các notification deliveries đang PENDING.
// Sử dụng FOR UPDATE SKIP LOCKED để đảm bảo chỉ có 1 worker xử lý 1 record tại một thời điểm,
// tránh tình trạng Race Condition trong môi trường phân tán (Microservices).
func (r *deliveryRepository) FetchPendingDeliveriesWithLock(ctx context.Context, batchSize int) ([]*domain.NotificationDelivery, error) {
	var deliveries []*domain.NotificationDelivery

	err := r.db.WithContext(ctx).
		Preload("Notification"). // Nạp dữ liệu Notification liên quan để lấy RecipientAccountId
		Clauses(clause.Locking{Strength: "UPDATE", Options: "SKIP LOCKED"}).
		Where("\"DeliveryStatus\" = ?", "PENDING").
		Limit(batchSize).
		Find(&deliveries).Error

	if err != nil {
		return nil, err
	}
	return deliveries, nil
}

// UpdateDeliveryStatus cập nhật record sau khi đã xử lý xong (thành công hoặc thất bại).
func (r *deliveryRepository) UpdateDeliveryStatus(ctx context.Context, delivery *domain.NotificationDelivery) error {
	// Sử dụng gorm để cập nhật các field thay đổi
	return r.db.WithContext(ctx).Save(delivery).Error
}

// GetAccountPreferences truy vấn cấu hình nhận thông báo (Account preferences) của người dùng
func (r *deliveryRepository) GetAccountPreferences(ctx context.Context, accountId int64) (*domain.CommunicationAccount, error) {
	var account domain.CommunicationAccount
	// Lưu ý: Tên cột DB phụ thuộc vào chiến lược đặt tên (naming strategy)
	err := r.db.WithContext(ctx).
		Where("\"CommunicationAccountId\" = ?", accountId).
		First(&account).Error

	if err != nil {
		return nil, err
	}
	return &account, nil
}
