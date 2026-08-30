package ports

import (
	"context"
	"github.com/fhub/interaction-service/internal/core/domain"
)

type IVoteRepository interface {
	Save(ctx context.Context, vote *domain.Vote) error
}

type IEventProducer interface {
	PublishEvent(ctx context.Context, topic string, payload interface{}) error
}

type ICacheService interface {
	Set(ctx context.Context, key string, value interface{}) error
	Get(ctx context.Context, key string) (string, error)
}
