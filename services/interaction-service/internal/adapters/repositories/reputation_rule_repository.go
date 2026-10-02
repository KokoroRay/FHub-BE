package repositories

import (
	"context"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"gorm.io/gorm"
)

type reputationRuleRepository struct {
	db *gorm.DB
}

func NewReputationRuleRepository(db *gorm.DB) ports.IReputationRuleRepository {
	return &reputationRuleRepository{db: db}
}

func (r *reputationRuleRepository) GetById(ctx context.Context, id int64) (*domain.ReputationRule, error) {
	var rule domain.ReputationRule
	err := r.db.WithContext(ctx).Where("\"ReputationRuleId\" = ?", id).First(&rule).Error
	if err != nil {
		if err == gorm.ErrRecordNotFound {
			return nil, nil
		}
		return nil, err
	}
	return &rule, nil
}

func (r *reputationRuleRepository) GetByCode(ctx context.Context, code string) (*domain.ReputationRule, error) {
	var rule domain.ReputationRule
	err := r.db.WithContext(ctx).Where("\"RuleCode\" = ?", code).First(&rule).Error
	if err != nil {
		if err == gorm.ErrRecordNotFound {
			return nil, nil
		}
		return nil, err
	}
	return &rule, nil
}

func (r *reputationRuleRepository) List(ctx context.Context, isActive ...*bool) ([]domain.ReputationRule, error) {
	var rules []domain.ReputationRule
	query := r.db.WithContext(ctx)
	if len(isActive) > 0 && isActive[0] != nil {
		query = query.Where("\"IsActive\" = ?", *isActive[0])
	}
	err := query.Order("\"ReputationRuleId\" ASC").Find(&rules).Error
	if err != nil {
		return nil, err
	}
	return rules, nil
}

func (r *reputationRuleRepository) ListActive(ctx context.Context) ([]domain.ReputationRule, error) {
	active := true
	return r.List(ctx, &active)
}

func (r *reputationRuleRepository) Create(ctx context.Context, rule *domain.ReputationRule) error {
	return r.db.WithContext(ctx).Create(rule).Error
}

func (r *reputationRuleRepository) Update(ctx context.Context, rule *domain.ReputationRule) error {
	rule.UpdatedAt = time.Now().UTC()
	return r.db.WithContext(ctx).Save(rule).Error
}
