package repositories

import (
	"context"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"gorm.io/gorm"
)

type engagementAccountRepository struct {
	db *gorm.DB
}

func NewEngagementAccountRepository(db *gorm.DB) ports.IEngagementAccountRepository {
	return &engagementAccountRepository{db: db}
}

func (r *engagementAccountRepository) GetByUserId(ctx context.Context, userId int64) (*domain.EngagementAccount, error) {
	var account domain.EngagementAccount
	err := r.db.WithContext(ctx).Where("UserId = ?", userId).First(&account).Error
	if err != nil {
		if err == gorm.ErrRecordNotFound {
			return nil, nil
		}
		return nil, err
	}
	return &account, nil
}

func (r *engagementAccountRepository) Create(ctx context.Context, account *domain.EngagementAccount) error {
	return r.db.WithContext(ctx).Create(account).Error
}
