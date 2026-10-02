package messaging

import (
	"context"
	"sync"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"github.com/fhub/interaction-service/pkg/logger"
)

type inMemoryEventBus struct {
	mu             sync.RWMutex
	reputationChan chan domain.ProcessReputationEventRequest
	badgeEvalChan  chan int64
	closed         bool
}

func NewInMemoryEventBus(bufferSize int) ports.IEventBus {
	if bufferSize <= 0 {
		bufferSize = 1000
	}
	return &inMemoryEventBus{
		reputationChan: make(chan domain.ProcessReputationEventRequest, bufferSize),
		badgeEvalChan:  make(chan int64, bufferSize),
	}
}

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
		// Queue full, drop or process non-blocking with warning
		logger.Warn("Reputation event bus buffer is full, dropping event")
		return domain.ErrInternal
	}
}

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
		logger.Warn("Badge evaluation bus buffer is full, dropping request")
		return domain.ErrInternal
	}
}

func (b *inMemoryEventBus) SubscribeReputationEvents() <-chan domain.ProcessReputationEventRequest {
	return b.reputationChan
}

func (b *inMemoryEventBus) SubscribeBadgeEvaluations() <-chan int64 {
	return b.badgeEvalChan
}

func (b *inMemoryEventBus) Close() {
	b.mu.Lock()
	defer b.mu.Unlock()

	if !b.closed {
		b.closed = true
		close(b.reputationChan)
		close(b.badgeEvalChan)
	}
}
