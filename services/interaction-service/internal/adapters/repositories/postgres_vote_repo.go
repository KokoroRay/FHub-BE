package repositories

import (
	"context"
	"github.com/fhub/interaction-service/internal/core/domain"
)

type PostgresVoteRepository struct{}

func NewPostgresVoteRepository() *PostgresVoteRepository {
	return &PostgresVoteRepository{}
}

func (r *PostgresVoteRepository) Save(ctx context.Context, vote *domain.Vote) error {
	return nil
}
