package repositories

import (
	"context"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"gorm.io/gorm"
)

// bookmarkRepository triển khai thao tác cơ sở dữ liệu cho bảng Bookmarks bằng GORM
type bookmarkRepository struct {
	db *gorm.DB
}

// NewBookmarkRepository khởi tạo bookmarkRepository
func NewBookmarkRepository(db *gorm.DB) ports.IBookmarkRepository {
	return &bookmarkRepository{db: db}
}

// Create thêm mới một bản ghi bookmark
func (r *bookmarkRepository) Create(ctx context.Context, bookmark *domain.Bookmark) error {
	return r.db.WithContext(ctx).Create(bookmark).Error
}

// Delete thực hiện xóa mềm bookmark bằng cách cập nhật cột RemovedAt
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

// GetById tìm bookmark đang hoạt động theo BookmarkId kèm thông tin đối tượng mục tiêu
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

// GetByAccountId lấy danh sách tất cả bookmark đang hoạt động của một tài khoản
func (r *bookmarkRepository) GetByAccountId(ctx context.Context, accountId int64) ([]domain.Bookmark, error) {
	var bookmarks []domain.Bookmark
	err := r.db.WithContext(ctx).
		Preload("EngagementTarget").
		Where("\"EngagementAccountId\" = ? AND \"RemovedAt\" IS NULL", accountId).
		Order("\"CreatedAt\" DESC").
		Find(&bookmarks).Error
	return bookmarks, err
}

// GetByAccountIdAndType lấy danh sách bookmark đang hoạt động của tài khoản lọc theo loại đối tượng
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

// CheckExists kiểm tra bookmark đang hoạt động đã tồn tại cho cặp tài khoản và đối tượng chưa
func (r *bookmarkRepository) CheckExists(ctx context.Context, accountId int64, targetId int64) (bool, error) {
	var count int64
	err := r.db.WithContext(ctx).Model(&domain.Bookmark{}).
		Where("\"EngagementAccountId\" = ? AND \"EngagementTargetId\" = ? AND \"RemovedAt\" IS NULL", accountId, targetId).
		Count(&count).Error
	return count > 0, err
}

// GetByAccountAndTarget tìm bookmark (kể cả đã xóa mềm) theo tài khoản và đối tượng mục tiêu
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

// Restore khôi phục bookmark đã xóa mềm và cập nhật lại ghi chú cùng thời gian tạo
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
