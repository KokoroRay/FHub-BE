package services

import (
	"context"
	"errors"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
)

var ErrCannotFollowSelf = errors.New("cannot follow yourself")

type followService struct {
	followRepo  ports.IFollowRepository
	targetRepo  ports.IEngagementTargetRepository
	accountRepo ports.IEngagementAccountRepository
}

func NewFollowService(
	followRepo ports.IFollowRepository,
	targetRepo ports.IEngagementTargetRepository,
	accountRepo ports.IEngagementAccountRepository,
) ports.IFollowService {
	return &followService{
		followRepo:  followRepo,
		targetRepo:  targetRepo,
		accountRepo: accountRepo,
	}
}

func (s *followService) getOrCreateAccount(ctx context.Context, userId int64) (*domain.EngagementAccount, error) {
	account, err := s.accountRepo.GetByUserId(ctx, userId)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if account == nil {
		account = &domain.EngagementAccount{
			UserId:          userId,
			ReputationScore: 0,
			IsActive:        true,
			CreatedAt:       time.Now(),
			UpdatedAt:       time.Now(),
		}
		if err := s.accountRepo.Create(ctx, account); err != nil {
			return nil, domain.ErrInternal
		}
	}
	return account, nil
}

func (s *followService) getOrCreateTarget(ctx context.Context, targetType string, externalTargetId int64) (*domain.EngagementTarget, error) {
	target, err := s.targetRepo.GetByExternalIdAndType(ctx, externalTargetId, targetType)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if target == nil {
		ownerId := externalTargetId
		target = &domain.EngagementTarget{
			TargetType:       targetType,
			ExternalTargetId: externalTargetId,
			OwnerUserId:      &ownerId,
			IsActive:         true,
			CreatedAt:        time.Now(),
			UpdatedAt:        time.Now(),
		}
		if err := s.targetRepo.Create(ctx, target); err != nil {
			return nil, domain.ErrInternal
		}
	}
	return target, nil
}

func (s *followService) FollowUser(ctx context.Context, currentUserId int64, targetUserId int64) error {
	if currentUserId == targetUserId {
		return ErrCannotFollowSelf
	}
	account, err := s.getOrCreateAccount(ctx, currentUserId)
	if err != nil {
		return err
	}
	target, err := s.getOrCreateTarget(ctx, "USER", targetUserId)
	if err != nil {
		return err
	}
	return s.followRepo.Follow(ctx, account.EngagementAccountId, target.EngagementTargetId)
}

func (s *followService) UnfollowUser(ctx context.Context, currentUserId int64, targetUserId int64) error {
	account, err := s.accountRepo.GetByUserId(ctx, currentUserId)
	if err != nil || account == nil {
		return nil
	}
	target, err := s.targetRepo.GetByExternalIdAndType(ctx, targetUserId, "USER")
	if err != nil || target == nil {
		return nil
	}
	return s.followRepo.Unfollow(ctx, account.EngagementAccountId, target.EngagementTargetId)
}

func (s *followService) GetFollowStatus(ctx context.Context, currentUserId int64, targetUserId int64) (*domain.FollowStatusResponse, error) {
	if currentUserId <= 0 || targetUserId <= 0 {
		return &domain.FollowStatusResponse{TargetUserId: targetUserId, IsFollowing: false}, nil
	}
	account, err := s.accountRepo.GetByUserId(ctx, currentUserId)
	if err != nil || account == nil {
		return &domain.FollowStatusResponse{TargetUserId: targetUserId, IsFollowing: false}, nil
	}
	target, err := s.targetRepo.GetByExternalIdAndType(ctx, targetUserId, "USER")
	if err != nil || target == nil {
		return &domain.FollowStatusResponse{TargetUserId: targetUserId, IsFollowing: false}, nil
	}
	isFollowing, err := s.followRepo.IsFollowing(ctx, account.EngagementAccountId, target.EngagementTargetId)
	if err != nil {
		return nil, err
	}
	return &domain.FollowStatusResponse{
		TargetUserId: targetUserId,
		IsFollowing:  isFollowing,
	}, nil
}

func (s *followService) GetFollowStats(ctx context.Context, currentUserId int64, targetUserId int64) (*domain.FollowStatsResponse, error) {
	target, err := s.getOrCreateTarget(ctx, "USER", targetUserId)
	if err != nil {
		return nil, err
	}

	followersCount, err := s.followRepo.GetFollowersCount(ctx, target.EngagementTargetId)
	if err != nil {
		return nil, err
	}

	targetAccount, err := s.getOrCreateAccount(ctx, targetUserId)
	if err != nil {
		return nil, err
	}

	followingCount, err := s.followRepo.GetFollowingCount(ctx, targetAccount.EngagementAccountId)
	if err != nil {
		return nil, err
	}

	var isFollowing bool
	if currentUserId > 0 {
		acc, _ := s.accountRepo.GetByUserId(ctx, currentUserId)
		if acc != nil {
			isFollowing, _ = s.followRepo.IsFollowing(ctx, acc.EngagementAccountId, target.EngagementTargetId)
		}
	}

	return &domain.FollowStatsResponse{
		UserId:         targetUserId,
		FollowersCount: followersCount,
		FollowingCount: followingCount,
		IsFollowing:    isFollowing,
	}, nil
}

func (s *followService) GetFollowers(ctx context.Context, targetUserId int64, page int, pageSize int) (*domain.FollowListResponse, error) {
	target, err := s.getOrCreateTarget(ctx, "USER", targetUserId)
	if err != nil {
		return nil, err
	}
	items, total, err := s.followRepo.GetFollowers(ctx, target.EngagementTargetId, page, pageSize)
	if err != nil {
		return nil, err
	}
	return &domain.FollowListResponse{
		Items:      items,
		TotalCount: total,
		Page:       page,
		PageSize:   pageSize,
	}, nil
}

func (s *followService) GetFollowing(ctx context.Context, targetUserId int64, page int, pageSize int) (*domain.FollowListResponse, error) {
	account, err := s.getOrCreateAccount(ctx, targetUserId)
	if err != nil {
		return nil, err
	}
	items, total, err := s.followRepo.GetFollowing(ctx, account.EngagementAccountId, page, pageSize)
	if err != nil {
		return nil, err
	}
	return &domain.FollowListResponse{
		Items:      items,
		TotalCount: total,
		Page:       page,
		PageSize:   pageSize,
	}, nil
}
