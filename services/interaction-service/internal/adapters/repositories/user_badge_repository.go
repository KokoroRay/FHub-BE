package repositories

import (
	"context"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"gorm.io/gorm"
)

type userBadgeRepository struct {
	db *gorm.DB
}

func NewUserBadgeRepository(db *gorm.DB) ports.IUserBadgeRepository {
	return &userBadgeRepository{db: db}
}

func (r *userBadgeRepository) Create(ctx context.Context, userBadge *domain.UserBadge) error {
	return r.db.WithContext(ctx).Create(userBadge).Error
}

func (r *userBadgeRepository) GetById(ctx context.Context, userBadgeId int64) (*domain.UserBadge, error) {
	var userBadge domain.UserBadge
	err := r.db.WithContext(ctx).Preload("Badge").Where("\"UserBadgeId\" = ?", userBadgeId).First(&userBadge).Error
	if err != nil {
		if err == gorm.ErrRecordNotFound {
			return nil, nil
		}
		return nil, err
	}
	return &userBadge, nil
}

func (r *userBadgeRepository) GetByAccountAndBadge(ctx context.Context, accountId int64, badgeId int64) (*domain.UserBadge, error) {
	var userBadge domain.UserBadge
	err := r.db.WithContext(ctx).Preload("Badge").
		Where("\"EngagementAccountId\" = ? AND \"BadgeId\" = ?", accountId, badgeId).
		First(&userBadge).Error
	if err != nil {
		if err == gorm.ErrRecordNotFound {
			return nil, nil
		}
		return nil, err
	}
	return &userBadge, nil
}

func (r *userBadgeRepository) ListActiveByAccountId(ctx context.Context, accountId int64) ([]domain.UserBadge, error) {
	var userBadges []domain.UserBadge
	err := r.db.WithContext(ctx).Preload("Badge").
		Where("\"EngagementAccountId\" = ? AND \"RevokedAt\" IS NULL", accountId).
		Order("\"AwardedAt\" DESC").
		Find(&userBadges).Error
	if err != nil {
		return nil, err
	}
	return userBadges, nil
}

func (r *userBadgeRepository) Revoke(ctx context.Context, userBadgeId int64, revokedAt time.Time) error {
	return r.db.WithContext(ctx).Model(&domain.UserBadge{}).
		Where("\"UserBadgeId\" = ?", userBadgeId).
		Update("RevokedAt", revokedAt).Error
}

func (r *userBadgeRepository) CountByBadgeId(ctx context.Context, badgeId int64) (int64, error) {
	var count int64
	err := r.db.WithContext(ctx).Model(&domain.UserBadge{}).
		Where("\"BadgeId\" = ?", badgeId).
		Count(&count).Error
	if err != nil {
		return 0, err
	}
	return count, nil
}
