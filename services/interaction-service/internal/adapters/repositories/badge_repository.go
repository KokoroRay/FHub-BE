package repositories

import (
	"context"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"gorm.io/gorm"
)

type badgeRepository struct {
	db *gorm.DB
}

func NewBadgeRepository(db *gorm.DB) ports.IBadgeRepository {
	return &badgeRepository{db: db}
}

func (r *badgeRepository) GetById(ctx context.Context, badgeId int64) (*domain.Badge, error) {
	var badge domain.Badge
	err := r.db.WithContext(ctx).Where("\"BadgeId\" = ?", badgeId).First(&badge).Error
	if err != nil {
		if err == gorm.ErrRecordNotFound {
			return nil, nil
		}
		return nil, err
	}
	return &badge, nil
}

func (r *badgeRepository) GetByCode(ctx context.Context, badgeCode string) (*domain.Badge, error) {
	var badge domain.Badge
	err := r.db.WithContext(ctx).Where("\"BadgeCode\" = ?", badgeCode).First(&badge).Error
	if err != nil {
		if err == gorm.ErrRecordNotFound {
			return nil, nil
		}
		return nil, err
	}
	return &badge, nil
}

func (r *badgeRepository) List(ctx context.Context, isActive ...*bool) ([]domain.Badge, error) {
	var badges []domain.Badge
	query := r.db.WithContext(ctx)
	if len(isActive) > 0 && isActive[0] != nil {
		query = query.Where("\"IsActive\" = ?", *isActive[0])
	}
	err := query.Order("\"CriteriaValue\" ASC, \"BadgeId\" ASC").Find(&badges).Error
	if err != nil {
		return nil, err
	}
	return badges, nil
}

func (r *badgeRepository) ListActive(ctx context.Context) ([]domain.Badge, error) {
	active := true
	return r.List(ctx, &active)
}

func (r *badgeRepository) Create(ctx context.Context, badge *domain.Badge) error {
	return r.db.WithContext(ctx).Create(badge).Error
}

func (r *badgeRepository) Update(ctx context.Context, badge *domain.Badge) error {
	badge.UpdatedAt = time.Now().UTC()
	return r.db.WithContext(ctx).Save(badge).Error
}

func (r *badgeRepository) Delete(ctx context.Context, badgeId int64) error {
	return r.db.WithContext(ctx).Where("\"BadgeId\" = ?", badgeId).Delete(&domain.Badge{}).Error
}
