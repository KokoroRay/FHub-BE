package repositories

import (
	"context"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"gorm.io/gorm"
)

type reputationTransactionRepository struct {
	db *gorm.DB
}

func NewReputationTransactionRepository(db *gorm.DB) ports.IReputationTransactionRepository {
	return &reputationTransactionRepository{db: db}
}

func (r *reputationTransactionRepository) Create(ctx context.Context, tx *domain.ReputationTransaction) error {
	return r.db.WithContext(ctx).Create(tx).Error
}

func (r *reputationTransactionRepository) GetTodayPointsByRule(ctx context.Context, accountId int64, ruleId int64, startOfDay time.Time) (int, error) {
	var totalPoints *int
	err := r.db.WithContext(ctx).Model(&domain.ReputationTransaction{}).
		Select("COALESCE(SUM(\"PointsDelta\"), 0)").
		Where("\"EngagementAccountId\" = ? AND \"ReputationRuleId\" = ? AND \"CreatedAt\" >= ? AND \"PointsDelta\" > 0 AND \"ReversedAt\" IS NULL",
			accountId, ruleId, startOfDay).
		Scan(&totalPoints).Error
	if err != nil {
		return 0, err
	}
	if totalPoints == nil {
		return 0, nil
	}
	return *totalPoints, nil
}

func (r *reputationTransactionRepository) CheckDuplicateVote(ctx context.Context, voteId int64) (bool, error) {
	var count int64
	err := r.db.WithContext(ctx).Model(&domain.ReputationTransaction{}).
		Where("\"VoteId\" = ? AND \"ReversedAt\" IS NULL", voteId).
		Count(&count).Error
	if err != nil {
		return false, err
	}
	return count > 0, nil
}

func (r *reputationTransactionRepository) CheckDuplicateSource(ctx context.Context, accountId int64, ruleId int64, sourceType string, sourceId int64) (bool, error) {
	var count int64
	err := r.db.WithContext(ctx).Model(&domain.ReputationTransaction{}).
		Where("\"EngagementAccountId\" = ? AND \"ReputationRuleId\" = ? AND \"SourceType\" = ? AND \"SourceId\" = ? AND \"ReversedAt\" IS NULL",
			accountId, ruleId, sourceType, sourceId).
		Count(&count).Error
	if err != nil {
		return false, err
	}
	return count > 0, nil
}

func (r *reputationTransactionRepository) ListByAccountId(ctx context.Context, accountId int64, limit int, offset int) ([]domain.ReputationTransaction, int64, error) {
	var total int64
	var txs []domain.ReputationTransaction

	query := r.db.WithContext(ctx).Model(&domain.ReputationTransaction{}).
		Where("\"EngagementAccountId\" = ?", accountId)

	if err := query.Count(&total).Error; err != nil {
		return nil, 0, err
	}

	err := query.Preload("ReputationRule").
		Order("\"ReputationTransactionId\" DESC").
		Limit(limit).
		Offset(offset).
		Find(&txs).Error
	if err != nil {
		return nil, 0, err
	}

	return txs, total, nil
}
