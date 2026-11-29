package ports

import (
	"context"

	"github.com/fhub/interaction-service/internal/core/domain"
)

// IEventBus định nghĩa giao diện phát và đăng ký sự kiện bất đồng bộ cho các Worker nền
type IEventBus interface {
	PublishReputationEvent(ctx context.Context, event domain.ProcessReputationEventRequest) error
	PublishBadgeEvaluation(ctx context.Context, userId int64) error
	SubscribeReputationEvents() <-chan domain.ProcessReputationEventRequest
	SubscribeBadgeEvaluations() <-chan int64
	Close()
}
