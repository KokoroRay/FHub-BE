package repositories

import (
	"context"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"gorm.io/gorm"
)

type bookmarkRepository struct {
	db *gorm.DB
}

func NewBookmarkRepository(db *gorm.DB) ports.IBookmarkRepository {
	return &bookmarkRepository{db: db}
}

func (r *bookmarkRepository) Create(ctx context.Context, bookmark *domain.Bookmark) error {
	return r.db.WithContext(ctx).Create(bookmark).Error
}

func (r *bookmarkRepository) Delete(ctx context.Context, bookmarkId int64, accountId int64) error {
	now := time.Now()
	result := r.db.WithContext(ctx).Model(&domain.Bookmark{}).
		Where("\"BookmarkId\" = ? AND \"EngagementAccountId\" = ? AND \"RemovedAt\" IS NULL", bookmarkId, accountId).
		Update("RemovedAt", &now)
	if result.Error != nil {
		return result.Error
	}
	if result.RowsAffected == 0 {
		return domain.ErrNotFound
	}
	return nil
}

func (r *bookmarkRepository) GetById(ctx context.Context, bookmarkId int64) (*domain.Bookmark, error) {
	var bookmark domain.Bookmark
	err := r.db.WithContext(ctx).
		Preload("EngagementTarget").
		Where("\"BookmarkId\" = ? AND \"RemovedAt\" IS NULL", bookmarkId).
		First(&bookmark).Error
	if err != nil {
		if err == gorm.ErrRecordNotFound {
			return nil, domain.ErrNotFound
		}
		return nil, err
	}
	return &bookmark, nil
}

func (r *bookmarkRepository) GetByAccountId(ctx context.Context, accountId int64) ([]domain.Bookmark, error) {
	var bookmarks []domain.Bookmark
	err := r.db.WithContext(ctx).
		Preload("EngagementTarget").
		Where("\"EngagementAccountId\" = ? AND \"RemovedAt\" IS NULL", accountId).
		Order("\"CreatedAt\" DESC").
		Find(&bookmarks).Error
	return bookmarks, err
}

func (r *bookmarkRepository) GetByAccountIdAndType(ctx context.Context, accountId int64, targetType string) ([]domain.Bookmark, error) {
	var bookmarks []domain.Bookmark
	err := r.db.WithContext(ctx).
		Preload("EngagementTarget").
		Where("\"EngagementAccountId\" = ? AND \"RemovedAt\" IS NULL", accountId).
		Where("\"EngagementTargetId\" IN (?)",
			r.db.Model(&domain.EngagementTarget{}).Select("\"EngagementTargetId\"").Where("\"TargetType\" = ?", targetType),
		).
		Order("\"CreatedAt\" DESC").
		Find(&bookmarks).Error
	return bookmarks, err
}

func (r *bookmarkRepository) CheckExists(ctx context.Context, accountId int64, targetId int64) (bool, error) {
	var count int64
	err := r.db.WithContext(ctx).Model(&domain.Bookmark{}).
		Where("\"EngagementAccountId\" = ? AND \"EngagementTargetId\" = ? AND \"RemovedAt\" IS NULL", accountId, targetId).
		Count(&count).Error
	return count > 0, err
}

func (r *bookmarkRepository) GetByAccountAndTarget(ctx context.Context, accountId int64, targetId int64) (*domain.Bookmark, error) {
	var bookmark domain.Bookmark
	err := r.db.WithContext(ctx).
		Preload("EngagementTarget").
		Where("\"EngagementAccountId\" = ? AND \"EngagementTargetId\" = ?", accountId, targetId).
		First(&bookmark).Error
	if err != nil {
		if err == gorm.ErrRecordNotFound {
			return nil, nil
		}
		return nil, err
	}
	return &bookmark, nil
}

func (r *bookmarkRepository) Restore(ctx context.Context, bookmarkId int64, note *string) (*domain.Bookmark, error) {
	now := time.Now()
	updates := map[string]interface{}{
		"RemovedAt": nil,
		"Note":      note,
		"CreatedAt": now,
	}
	err := r.db.WithContext(ctx).Model(&domain.Bookmark{}).
		Where("\"BookmarkId\" = ?", bookmarkId).
		Updates(updates).Error
	if err != nil {
		return nil, err
	}
	return r.GetById(ctx, bookmarkId)
}
