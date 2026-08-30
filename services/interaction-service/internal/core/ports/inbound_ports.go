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
