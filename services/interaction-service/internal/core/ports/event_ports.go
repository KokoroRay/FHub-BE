package ports

import (
	"context"

	"github.com/fhub/interaction-service/internal/core/domain"
)

// IEventBus defines an asynchronous event publisher and subscriber for system background workers
type IEventBus interface {
	PublishReputationEvent(ctx context.Context, event domain.ProcessReputationEventRequest) error
	PublishBadgeEvaluation(ctx context.Context, userId int64) error
	SubscribeReputationEvents() <-chan domain.ProcessReputationEventRequest
	SubscribeBadgeEvaluations() <-chan int64
	Close()
}
