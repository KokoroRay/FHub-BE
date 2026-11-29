package repositories

import (
	"context"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"gorm.io/gorm"
)

// voteRepository triển khai thao tác cơ sở dữ liệu cho bảng Votes bằng GORM
type voteRepository struct {
	db *gorm.DB
}

// NewVoteRepository khởi tạo voteRepository
func NewVoteRepository(db *gorm.DB) ports.IVoteRepository {
	return &voteRepository{db: db}
}

// GetVotesByAccountId lấy danh sách các lượt vote đang hoạt động của một tài khoản
func (r *voteRepository) GetVotesByAccountId(ctx context.Context, accountId int64) ([]domain.Vote, error) {
	var votes []domain.Vote
	err := r.db.WithContext(ctx).
		Preload("EngagementTarget").
		Where(`"EngagementAccountId" = ? AND "RevokedAt" IS NULL`, accountId).
		Order(`"CreatedAt" DESC`).
		Find(&votes).Error
	return votes, err
}

// GetByAccountAndTarget tìm bản ghi vote theo cặp tài khoản và đối tượng mục tiêu
func (r *voteRepository) GetByAccountAndTarget(ctx context.Context, accountId int64, targetId int64) (*domain.Vote, error) {
	var vote domain.Vote
	err := r.db.WithContext(ctx).
		Where(`"EngagementAccountId" = ? AND "EngagementTargetId" = ?`, accountId, targetId).
		First(&vote).Error
	if err != nil {
		if err == gorm.ErrRecordNotFound {
			return nil, nil
		}
		return nil, err
	}
	return &vote, nil
}

// Create lưu mới một bản ghi Vote
func (r *voteRepository) Create(ctx context.Context, vote *domain.Vote) error {
	return r.db.WithContext(ctx).Create(vote).Error
}

// UpdateVote cập nhật giá trị vote, trạng thái thu hồi và thời điểm chỉnh sửa
func (r *voteRepository) UpdateVote(ctx context.Context, vote *domain.Vote) error {
	vote.UpdatedAt = time.Now()
	return r.db.WithContext(ctx).
		Model(vote).
		Select("VoteValue", "RevokedAt", "UpdatedAt").
		Updates(map[string]interface{}{
			"VoteValue": vote.VoteValue,
			"RevokedAt": vote.RevokedAt,
			"UpdatedAt": vote.UpdatedAt,
		}).Error
}

// CountByTargetAndValue đếm số lượt vote đang hoạt động theo giá trị cho một đối tượng
func (r *voteRepository) CountByTargetAndValue(ctx context.Context, targetId int64, voteValue int16) (int64, error) {
	var count int64
	err := r.db.WithContext(ctx).Model(&domain.Vote{}).
		Where(`"EngagementTargetId" = ? AND "VoteValue" = ? AND "RevokedAt" IS NULL`, targetId, voteValue).
		Count(&count).Error
	return count, err
}
