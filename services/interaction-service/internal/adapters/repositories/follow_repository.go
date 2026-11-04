package repositories

import (
	"context"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"gorm.io/gorm"
)

type followRepository struct {
	db *gorm.DB
}

func NewFollowRepository(db *gorm.DB) ports.IFollowRepository {
	return &followRepository{db: db}
}

func (r *followRepository) Follow(ctx context.Context, accountId int64, targetId int64) error {
	var follow domain.Follow
	err := r.db.WithContext(ctx).Table(`"Interaction"."Follows"`).
		Where(`"EngagementAccountId" = ? AND "EngagementTargetId" = ?`, accountId, targetId).
		First(&follow).Error

	now := time.Now()
	if err == nil {
		return r.db.WithContext(ctx).Table(`"Interaction"."Follows"`).
			Where(`"FollowId" = ?`, follow.FollowId).
			Updates(map[string]interface{}{
				"UnfollowedAt": nil,
				"CreatedAt":    now,
			}).Error
	}

	if err == gorm.ErrRecordNotFound {
		newFollow := domain.Follow{
			EngagementAccountId: accountId,
			EngagementTargetId:  targetId,
			CreatedAt:           now,
			UnfollowedAt:        nil,
		}
		return r.db.WithContext(ctx).Table(`"Interaction"."Follows"`).Create(&newFollow).Error
	}

	return err
}

func (r *followRepository) Unfollow(ctx context.Context, accountId int64, targetId int64) error {
	now := time.Now()
	return r.db.WithContext(ctx).Table(`"Interaction"."Follows"`).
		Where(`"EngagementAccountId" = ? AND "EngagementTargetId" = ? AND "UnfollowedAt" IS NULL`, accountId, targetId).
		Update("UnfollowedAt", &now).Error
}

func (r *followRepository) IsFollowing(ctx context.Context, accountId int64, targetId int64) (bool, error) {
	var count int64
	err := r.db.WithContext(ctx).Table(`"Interaction"."Follows"`).
		Where(`"EngagementAccountId" = ? AND "EngagementTargetId" = ? AND "UnfollowedAt" IS NULL`, accountId, targetId).
		Count(&count).Error
	return count > 0, err
}

func (r *followRepository) GetFollowersCount(ctx context.Context, targetId int64) (int64, error) {
	var count int64
	err := r.db.WithContext(ctx).Table(`"Interaction"."Follows"`).
		Where(`"EngagementTargetId" = ? AND "UnfollowedAt" IS NULL`, targetId).
		Count(&count).Error
	return count, err
}

func (r *followRepository) GetFollowingCount(ctx context.Context, accountId int64) (int64, error) {
	var count int64
	err := r.db.WithContext(ctx).Table(`"Interaction"."Follows" AS f`).
		Joins(`JOIN "Interaction"."EngagementTargets" AS et ON et."EngagementTargetId" = f."EngagementTargetId"`).
		Where(`f."EngagementAccountId" = ? AND et."TargetType" = 'USER' AND f."UnfollowedAt" IS NULL`, accountId).
		Count(&count).Error
	return count, err
}

func (r *followRepository) GetFollowers(ctx context.Context, targetId int64, page int, pageSize int) ([]domain.FollowUserItem, int64, error) {
	if page < 1 {
		page = 1
	}
	if pageSize < 1 || pageSize > 100 {
		pageSize = 20
	}
	offset := (page - 1) * pageSize

	var totalCount int64
	baseQuery := r.db.WithContext(ctx).Table(`"Interaction"."Follows"`).
		Where(`"EngagementTargetId" = ? AND "UnfollowedAt" IS NULL`, targetId)

	if err := baseQuery.Count(&totalCount).Error; err != nil {
		return nil, 0, err
	}

	type followerResult struct {
		UserId    int64     `gorm:"column:UserId"`
		CreatedAt time.Time `gorm:"column:CreatedAt"`
	}

	var results []followerResult
	err := r.db.WithContext(ctx).Table(`"Interaction"."Follows" AS f`).
		Select(`ea."UserId", f."CreatedAt"`).
		Joins(`JOIN "Interaction"."EngagementAccounts" AS ea ON ea."EngagementAccountId" = f."EngagementAccountId"`).
		Where(`f."EngagementTargetId" = ? AND f."UnfollowedAt" IS NULL`, targetId).
		Order(`f."CreatedAt" DESC`).
		Limit(pageSize).
		Offset(offset).
		Scan(&results).Error

	if err != nil {
		return nil, 0, err
	}

	items := make([]domain.FollowUserItem, len(results))
	for i, res := range results {
		items[i] = domain.FollowUserItem{
			UserId:     res.UserId,
			FollowedAt: res.CreatedAt,
		}
	}

	return items, totalCount, nil
}

func (r *followRepository) GetFollowing(ctx context.Context, accountId int64, page int, pageSize int) ([]domain.FollowUserItem, int64, error) {
	if page < 1 {
		page = 1
	}
	if pageSize < 1 || pageSize > 100 {
		pageSize = 20
	}
	offset := (page - 1) * pageSize

	type followingResult struct {
		UserId    int64     `gorm:"column:ExternalTargetId"`
		CreatedAt time.Time `gorm:"column:CreatedAt"`
	}

	baseQuery := r.db.WithContext(ctx).Table(`"Interaction"."Follows" AS f`).
		Joins(`JOIN "Interaction"."EngagementTargets" AS et ON et."EngagementTargetId" = f."EngagementTargetId"`).
		Where(`f."EngagementAccountId" = ? AND et."TargetType" = 'USER' AND f."UnfollowedAt" IS NULL`, accountId)

	var totalCount int64
	if err := baseQuery.Count(&totalCount).Error; err != nil {
		return nil, 0, err
	}

	var results []followingResult
	err := r.db.WithContext(ctx).Table(`"Interaction"."Follows" AS f`).
		Select(`et."ExternalTargetId", f."CreatedAt"`).
		Joins(`JOIN "Interaction"."EngagementTargets" AS et ON et."EngagementTargetId" = f."EngagementTargetId"`).
		Where(`f."EngagementAccountId" = ? AND et."TargetType" = 'USER' AND f."UnfollowedAt" IS NULL`, accountId).
		Order(`f."CreatedAt" DESC`).
		Limit(pageSize).
		Offset(offset).
		Scan(&results).Error

	if err != nil {
		return nil, 0, err
	}

	items := make([]domain.FollowUserItem, len(results))
	for i, res := range results {
		items[i] = domain.FollowUserItem{
			UserId:     res.UserId,
			FollowedAt: res.CreatedAt,
		}
	}

	return items, totalCount, nil
}
