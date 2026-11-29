package repositories

import (
	"context"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"gorm.io/gorm"
)

// userBadgeRepository triển khai thao tác cơ sở dữ liệu cho bảng UserBadges bằng GORM
type userBadgeRepository struct {
	db *gorm.DB
}

// NewUserBadgeRepository khởi tạo userBadgeRepository
func NewUserBadgeRepository(db *gorm.DB) ports.IUserBadgeRepository {
	return &userBadgeRepository{db: db}
}

// Create lưu mới bản ghi trao Badge cho người dùng
func (r *userBadgeRepository) Create(ctx context.Context, userBadge *domain.UserBadge) error {
	return r.db.WithContext(ctx).Create(userBadge).Error
}

// GetById tìm bản ghi UserBadge theo UserBadgeId kèm thông tin Badge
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

// GetByAccountAndBadge tìm bản ghi UserBadge theo cặp tài khoản và BadgeId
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

// ListActiveByAccountId lấy danh sách các Badge đang hiệu lực (chưa thu hồi) của tài khoản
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

// Revoke đánh dấu thu hồi Badge bằng cách cập nhật thời điểm RevokedAt
func (r *userBadgeRepository) Revoke(ctx context.Context, userBadgeId int64, revokedAt time.Time) error {
	return r.db.WithContext(ctx).Model(&domain.UserBadge{}).
		Where("\"UserBadgeId\" = ?", userBadgeId).
		Update("RevokedAt", revokedAt).Error
}

// CountByBadgeId đếm tổng số lần một Badge đã được trao cho người dùng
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
