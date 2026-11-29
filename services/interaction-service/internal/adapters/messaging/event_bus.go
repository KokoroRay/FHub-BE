package messaging

import (
	"context"
	"sync"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"github.com/fhub/interaction-service/pkg/logger"
)

// inMemoryEventBus triển khai Event Bus trong bộ nhớ bằng Go channel cho các Worker nền
type inMemoryEventBus struct {
	mu             sync.RWMutex
	reputationChan chan domain.ProcessReputationEventRequest
	badgeEvalChan  chan int64
	closed         bool
}

// NewInMemoryEventBus khởi tạo Event Bus với kích thước hàng đợi đệm cho các kênh sự kiện
func NewInMemoryEventBus(bufferSize int) ports.IEventBus {
	if bufferSize <= 0 {
		bufferSize = 1000
	}
	return &inMemoryEventBus{
		reputationChan: make(chan domain.ProcessReputationEventRequest, bufferSize),
		badgeEvalChan:  make(chan int64, bufferSize),
	}
}

// PublishReputationEvent đẩy sự kiện tính điểm Karma vào kênh hàng đợi theo cơ chế không chặn
func (b *inMemoryEventBus) PublishReputationEvent(ctx context.Context, event domain.ProcessReputationEventRequest) error {
	b.mu.RLock()
	defer b.mu.RUnlock()

	if b.closed {
		return domain.ErrInternal
	}

	select {
	case b.reputationChan <- event:
		return nil
	default:
		// Hàng đợi đã đầy -> bỏ qua sự kiện và ghi cảnh báo để không chặn luồng chính
		logger.Warn("Reputation event bus buffer is full, dropping event")
		return domain.ErrInternal
	}
}

// PublishBadgeEvaluation đẩy yêu cầu đánh giá Badge của người dùng vào kênh hàng đợi
func (b *inMemoryEventBus) PublishBadgeEvaluation(ctx context.Context, userId int64) error {
	b.mu.RLock()
	defer b.mu.RUnlock()

	if b.closed {
		return domain.ErrInternal
	}

	select {
	case b.badgeEvalChan <- userId:
		return nil
	default:
		// Hàng đợi đã đầy -> bỏ qua yêu cầu và ghi cảnh báo
		logger.Warn("Badge evaluation bus buffer is full, dropping request")
		return domain.ErrInternal
	}
}

// SubscribeReputationEvents trả về kênh chỉ đọc để Worker nhận sự kiện tính điểm Karma
func (b *inMemoryEventBus) SubscribeReputationEvents() <-chan domain.ProcessReputationEventRequest {
	return b.reputationChan
}

// SubscribeBadgeEvaluations trả về kênh chỉ đọc để Worker nhận yêu cầu đánh giá Badge
func (b *inMemoryEventBus) SubscribeBadgeEvaluations() <-chan int64 {
	return b.badgeEvalChan
}

// Close đóng an toàn các kênh sự kiện của Event Bus khi tắt ứng dụng
func (b *inMemoryEventBus) Close() {
	b.mu.Lock()
	defer b.mu.Unlock()

	if !b.closed {
		b.closed = true
		close(b.reputationChan)
		close(b.badgeEvalChan)
	}
}
