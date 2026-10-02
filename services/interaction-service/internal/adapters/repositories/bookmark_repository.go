package repositories

import (
	"context"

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
	// Hard delete or set RemovedAt? The entity has RemovedAt. Let's do a soft delete if RemovedAt exists, or hard delete. 
	// The problem says "Remove Bookmark". Hard delete is simpler unless specified. We will hard delete for now.
	result := r.db.WithContext(ctx).Where("BookmarkId = ? AND EngagementAccountId = ?", bookmarkId, accountId).Delete(&domain.Bookmark{})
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
	err := r.db.WithContext(ctx).Where("BookmarkId = ?", bookmarkId).First(&bookmark).Error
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
		Where("EngagementAccountId = ?", accountId).
		Find(&bookmarks).Error
	return bookmarks, err
}

func (r *bookmarkRepository) GetByAccountIdAndType(ctx context.Context, accountId int64, targetType string) ([]domain.Bookmark, error) {
	var bookmarks []domain.Bookmark
	err := r.db.WithContext(ctx).
		Joins("JOIN engagement_targets et ON et.EngagementTargetId = bookmarks.EngagementTargetId").
		Where("bookmarks.EngagementAccountId = ? AND et.TargetType = ?", accountId, targetType).
		Preload("EngagementTarget").
		Find(&bookmarks).Error
	return bookmarks, err
}

func (r *bookmarkRepository) CheckExists(ctx context.Context, accountId int64, targetId int64) (bool, error) {
	var count int64
	err := r.db.WithContext(ctx).Model(&domain.Bookmark{}).
		Where("EngagementAccountId = ? AND EngagementTargetId = ?", accountId, targetId).
		Count(&count).Error
	return count > 0, err
}
