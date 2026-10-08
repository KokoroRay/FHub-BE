package repositories

import (
	"context"

	"github.com/fhub/interaction-service/internal/core/domain"
	"gorm.io/gorm"
)

type voteRepository struct {
	db *gorm.DB
}

func NewVoteRepository(db *gorm.DB) *voteRepository {
	return &voteRepository{db: db}
}

func (r *voteRepository) GetVotesByAccountId(ctx context.Context, accountId int64) ([]domain.Vote, error) {
	var votes []domain.Vote
	err := r.db.WithContext(ctx).
		Preload("EngagementTarget").
		Where(`"EngagementAccountId" = ?`, accountId).
		Order(`"CreatedAt" DESC`).
		Find(&votes).Error
	return votes, err
}
