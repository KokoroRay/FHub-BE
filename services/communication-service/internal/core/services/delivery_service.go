package services

import (
	"context"
	"fmt"
	"time"

	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/pkg/logger"
)

// deliveryService triển khai nghiệp vụ xử lý và phân phối thông báo qua các kênh gửi.
type deliveryService struct {
	repo ports.IDeliveryRepository
}

// NewDeliveryService khởi tạo logic xử lý nghiệp vụ cho Delivery
func NewDeliveryService(repo ports.IDeliveryRepository) ports.IDeliveryService {
	return &deliveryService{repo: repo}
}

// ProcessPendingDeliveries quét các thông báo chờ gửi, kiểm tra quyền nhận thông báo của người dùng và giả lập gửi.
func (s *deliveryService) ProcessPendingDeliveries(ctx context.Context, batchSize int) (int, error) {
	// 1. Lấy lô (batch) các thông báo đang PENDING, khóa dòng để tránh race condition
	deliveries, err := s.repo.FetchPendingDeliveriesWithLock(ctx, batchSize)
	if err != nil {
		return 0, err
	}

	processedCount := 0
	now := time.Now()

	for _, d := range deliveries {
		// Bỏ qua nếu dữ liệu không hợp lệ (không có Notification liên kết)
		if d.Notification == nil {
			d.DeliveryStatus = "FAILED"
			reason := "Missing related Notification record"
			d.FailureReason = &reason
			d.FailedAt = &now
			_ = s.repo.UpdateDeliveryStatus(ctx, d)
			continue
		}

		// 2. Lấy preferences của người nhận từ CommunicationAccounts
		acc, err := s.repo.GetAccountPreferences(ctx, d.Notification.RecipientAccountId)
		if err != nil {
			// Lỗi không tìm thấy Account
			d.DeliveryStatus = "FAILED"
			reason := "Account preferences not found"
			d.FailureReason = &reason
			d.FailedAt = &now
			d.AttemptCount++
			_ = s.repo.UpdateDeliveryStatus(ctx, d)
			continue
		}

		// 3. Kiểm tra kênh gửi (EMAIL hoặc PUSH) với cấu hình bật/tắt của người dùng
		canSend := false
		reasonFailed := ""

		if d.Channel == "EMAIL" {
			canSend = acc.EmailNotificationsEnabled
			if !canSend {
				reasonFailed = "User disabled email notifications"
			}
		} else if d.Channel == "PUSH" {
			canSend = acc.PushNotificationsEnabled
			if !canSend {
				reasonFailed = "User disabled push notifications"
			}
		} else {
			// Kênh gửi lạ, không hỗ trợ
			reasonFailed = "Unsupported delivery channel"
		}

		d.AttemptCount++

		// 4. Quyết định trạng thái
		if canSend {
			// (Ở hệ thống thực tế sẽ gọi Email/Push Provider API như SendGrid, Firebase Cloud Messaging ở đây)
			// Mock thành công:
			d.DeliveryStatus = "SENT"
			d.SentAt = &now
			d.DeliveredAt = &now // Giả định tới nơi ngay lập tức
			mockMsgId := "mock-id-success"
			d.ProviderMessageId = &mockMsgId
			logger.Info(fmt.Sprintf("Mock sent notification success | channel: %s | recipientId: %d", d.Channel, d.Notification.RecipientAccountId))
		} else {
			// Từ chối gửi
			d.DeliveryStatus = "FAILED"
			d.FailureReason = &reasonFailed
			d.FailedAt = &now
			logger.Warn(fmt.Sprintf("Mock sent notification failed | reason: %s | recipientId: %d", reasonFailed, d.Notification.RecipientAccountId))
		}

		// 5. Cập nhật lại cơ sở dữ liệu
		if err := s.repo.UpdateDeliveryStatus(ctx, d); err != nil {
			logger.Error(fmt.Sprintf("Failed to update delivery status | deliveryId: %d | err: %v", d.NotificationDeliveryId, err))
			// Không return lỗi toàn hàm để không làm dừng tiến trình của các delivery khác
		} else {
			processedCount++
		}
	}

	return processedCount, nil
}
