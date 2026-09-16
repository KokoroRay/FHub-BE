package repositories

import (
	"context"
	"errors"
	"strings"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"gorm.io/gorm"
)

type BadgeRepository struct {
	db *gorm.DB
}

func NewBadgeRepository(db *gorm.DB) ports.IBadgeRepository {
	return &BadgeRepository{db: db}
}

func (r *BadgeRepository) Create(ctx context.Context, badge *domain.Badge) error {
	return r.db.WithContext(ctx).Create(badge).Error
}

func (r *BadgeRepository) GetByID(ctx context.Context, id int) (*domain.Badge, error) {
	var badge domain.Badge
	err := r.db.WithContext(ctx).First(&badge, "badgeid = ?", id).Error
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, domain.ErrBadgeNotFound
		}
		return nil, err
	}
	return &badge, nil
}

func (r *BadgeRepository) GetAll(ctx context.Context, search string, isActive *bool) ([]domain.Badge, error) {
	var badges []domain.Badge
	query := r.db.WithContext(ctx).Model(&domain.Badge{})

	if isActive != nil {
		query = query.Where("isactive = ?", *isActive)
	}

	if search != "" {
		term := "%" + strings.ToLower(strings.TrimSpace(search)) + "%"
		query = query.Where("LOWER(badgename) LIKE ? OR LOWER(badgecode) LIKE ?", term, term)
	}

	err := query.Order("badgeid ASC").Find(&badges).Error
	return badges, err
}

func (r *BadgeRepository) Update(ctx context.Context, badge *domain.Badge) error {
	return r.db.WithContext(ctx).Save(badge).Error
}

func (r *BadgeRepository) Delete(ctx context.Context, id int) error {
	return r.db.WithContext(ctx).Delete(&domain.Badge{}, "badgeid = ?", id).Error
}

func (r *BadgeRepository) GetByCode(ctx context.Context, code string) (*domain.Badge, error) {
	var badge domain.Badge
	err := r.db.WithContext(ctx).First(&badge, "LOWER(badgecode) = ?", strings.ToLower(strings.TrimSpace(code))).Error
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, nil
		}
		return nil, err
	}
	return &badge, nil
}

func (r *BadgeRepository) GetByName(ctx context.Context, name string) (*domain.Badge, error) {
	var badge domain.Badge
	err := r.db.WithContext(ctx).First(&badge, "LOWER(badgename) = ?", strings.ToLower(strings.TrimSpace(name))).Error
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, nil
		}
		return nil, err
	}
	return &badge, nil
}

func (r *BadgeRepository) IsInUse(ctx context.Context, badgeID int) (bool, error) {
	var count int64
	err := r.db.WithContext(ctx).Model(&domain.UserBadge{}).Where("badgeid = ?", badgeID).Count(&count).Error
	return count > 0, err
}
