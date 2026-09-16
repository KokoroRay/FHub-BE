package ports

import (
	"context"
	"github.com/fhub/interaction-service/internal/core/domain"
)

type IVoteService interface {
	CastVote(ctx context.Context, vote *domain.Vote) error
}

type IKarmaService interface {
	CalculateKarma(ctx context.Context, userID string) (int, error)
}

type IBadgeService interface {
	CreateBadge(ctx context.Context, req *domain.CreateBadgeRequest) (*domain.Badge, error)
	GetBadgeByID(ctx context.Context, id int) (*domain.Badge, error)
	GetBadgesList(ctx context.Context, search string, isActive *bool) ([]domain.Badge, error)
	UpdateBadge(ctx context.Context, id int, req *domain.UpdateBadgeRequest) (*domain.Badge, error)
	DeleteBadge(ctx context.Context, id int) error
}

