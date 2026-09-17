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

type IBadgeRepository interface {
	Create(ctx context.Context, badge *domain.Badge) error
	GetByID(ctx context.Context, id int) (*domain.Badge, error)
	GetAll(ctx context.Context, search string, isActive *bool) ([]domain.Badge, error)
	Update(ctx context.Context, badge *domain.Badge) error
	Delete(ctx context.Context, id int) error
	GetByCode(ctx context.Context, code string) (*domain.Badge, error)
	GetByName(ctx context.Context, name string) (*domain.Badge, error)
	IsInUse(ctx context.Context, badgeID int) (bool, error)
}

