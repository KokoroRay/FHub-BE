package services

import (
	"context"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
)

type voteService struct {
	voteRepo    ports.IVoteRepository
	targetRepo  ports.IEngagementTargetRepository
	accountRepo ports.IEngagementAccountRepository
}

func NewVoteService(
	vr ports.IVoteRepository,
	ar ports.IEngagementAccountRepository,
	tr ports.IEngagementTargetRepository,
) ports.IVoteService {
	return &voteService{
		voteRepo:    vr,
		accountRepo: ar,
		targetRepo:  tr,
	}
}

// getOrCreateAccount resolves or lazily provisions an EngagementAccount for the user.
func (s *voteService) getOrCreateAccount(ctx context.Context, userId int64) (*domain.EngagementAccount, error) {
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

// getOrCreateTarget resolves or lazily provisions an EngagementTarget for the external content.
func (s *voteService) getOrCreateTarget(ctx context.Context, targetType string, externalTargetId int64) (*domain.EngagementTarget, error) {
	target, err := s.targetRepo.GetByExternalIdAndType(ctx, externalTargetId, targetType)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if target == nil {
		target = &domain.EngagementTarget{
			TargetType:       targetType,
			ExternalTargetId: externalTargetId,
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

// mapVote converts a Vote entity to a VoteResponse DTO.
func mapVote(v *domain.Vote, targetType string, externalTargetId int64) *domain.VoteResponse {
	return &domain.VoteResponse{
		VoteId:     v.VoteId,
		TargetType: targetType,
		TargetId:   externalTargetId,
		VoteValue:  v.VoteValue,
		RevokedAt:  v.RevokedAt,
		CreatedAt:  v.CreatedAt,
		UpdatedAt:  v.UpdatedAt,
	}
}

// ─── GetUserVoteHistory ──────────────────────────────────────────────────────

func (s *voteService) GetUserVoteHistory(ctx context.Context, userId int64) ([]domain.Vote, error) {
	account, err := s.accountRepo.GetByUserId(ctx, userId)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if account == nil {
		return []domain.Vote{}, nil
	}
	return s.voteRepo.GetVotesByAccountId(ctx, account.EngagementAccountId)
}

// ─── ProcessVote ─────────────────────────────────────────────────────────────

// ProcessVote implements toggle-vote logic:
//   - No existing vote  → create with requested value.
//   - Existing revoked  → reactivate with requested value.
//   - Same value        → toggle off (revoke).
//   - Different value   → change direction (update value).
func (s *voteService) ProcessVote(ctx context.Context, userId int64, req domain.ProcessVoteRequest) (*domain.VoteResponse, error) {
	// Validate input
	if err := domain.ValidateProcessVoteRequest(&req); err != nil {
		return nil, err
	}
	targetType, _ := domain.NormalizeVoteTargetType(req.TargetType)

	account, err := s.getOrCreateAccount(ctx, userId)
	if err != nil {
		return nil, err
	}
	if !account.IsActive {
		return nil, domain.ErrAccountDeactivated
	}

	target, err := s.getOrCreateTarget(ctx, targetType, req.TargetId)
	if err != nil {
		return nil, err
	}

	existing, err := s.voteRepo.GetByAccountAndTarget(ctx, account.EngagementAccountId, target.EngagementTargetId)
	if err != nil {
		return nil, domain.ErrInternal
	}

	now := time.Now()

	if existing == nil {
		// No vote yet → create fresh
		vote := &domain.Vote{
			EngagementTargetId:  target.EngagementTargetId,
			EngagementAccountId: account.EngagementAccountId,
			VoteValue:           req.VoteValue,
			CreatedAt:           now,
			UpdatedAt:           now,
		}
		if err := s.voteRepo.Create(ctx, vote); err != nil {
			return nil, domain.ErrInternal
		}
		return mapVote(vote, targetType, req.TargetId), nil
	}

	if existing.RevokedAt != nil {
		// Previously revoked → reactivate with new value
		existing.RevokedAt = nil
		existing.VoteValue = req.VoteValue
		existing.UpdatedAt = now
		if err := s.voteRepo.UpdateVote(ctx, existing); err != nil {
			return nil, domain.ErrInternal
		}
		return mapVote(existing, targetType, req.TargetId), nil
	}

	// Active vote exists
	if existing.VoteValue == req.VoteValue {
		// Same direction → toggle off (revoke)
		existing.RevokedAt = &now
		existing.UpdatedAt = now
		if err := s.voteRepo.UpdateVote(ctx, existing); err != nil {
			return nil, domain.ErrInternal
		}
		return mapVote(existing, targetType, req.TargetId), nil
	}

	// Different direction → change vote
	existing.VoteValue = req.VoteValue
	existing.UpdatedAt = now
	if err := s.voteRepo.UpdateVote(ctx, existing); err != nil {
		return nil, domain.ErrInternal
	}
	return mapVote(existing, targetType, req.TargetId), nil
}

// ─── RemoveVote ──────────────────────────────────────────────────────────────

func (s *voteService) RemoveVote(ctx context.Context, userId int64, targetType string, targetId int64) error {
	canonicalType, err := domain.NormalizeVoteTargetType(targetType)
	if err != nil {
		return err
	}
	if targetId <= 0 {
		return domain.ErrInvalidInput
	}

	account, err := s.accountRepo.GetByUserId(ctx, userId)
	if err != nil {
		return domain.ErrInternal
	}
	if account == nil {
		return domain.ErrNotFound
	}

	target, err := s.targetRepo.GetByExternalIdAndType(ctx, targetId, canonicalType)
	if err != nil {
		return domain.ErrInternal
	}
	if target == nil {
		return domain.ErrNotFound
	}

	existing, err := s.voteRepo.GetByAccountAndTarget(ctx, account.EngagementAccountId, target.EngagementTargetId)
	if err != nil {
		return domain.ErrInternal
	}
	if existing == nil || existing.RevokedAt != nil {
		return domain.ErrNotFound
	}

	now := time.Now()
	existing.RevokedAt = &now
	existing.UpdatedAt = now
	if err := s.voteRepo.UpdateVote(ctx, existing); err != nil {
		return domain.ErrInternal
	}
	return nil
}

// ─── GetVoteStats ─────────────────────────────────────────────────────────────

func (s *voteService) GetVoteStats(ctx context.Context, userId int64, targetType string, targetId int64) (*domain.VoteStatsResponse, error) {
	canonicalType, err := domain.NormalizeVoteTargetType(targetType)
	if err != nil {
		return nil, err
	}
	if targetId <= 0 {
		return nil, domain.ErrInvalidInput
	}

	target, err := s.targetRepo.GetByExternalIdAndType(ctx, targetId, canonicalType)
	if err != nil {
		return nil, domain.ErrInternal
	}
	// Target not found means no votes have been cast yet → return zeroes
	if target == nil {
		return &domain.VoteStatsResponse{
			TargetType:    canonicalType,
			TargetId:      targetId,
			UpvoteCount:   0,
			DownvoteCount: 0,
			NetScore:      0,
			MyVoteValue:   nil,
		}, nil
	}

	upvotes, err := s.voteRepo.CountByTargetAndValue(ctx, target.EngagementTargetId, 1)
	if err != nil {
		return nil, domain.ErrInternal
	}
	downvotes, err := s.voteRepo.CountByTargetAndValue(ctx, target.EngagementTargetId, -1)
	if err != nil {
		return nil, domain.ErrInternal
	}

	stats := &domain.VoteStatsResponse{
		TargetType:    canonicalType,
		TargetId:      targetId,
		UpvoteCount:   upvotes,
		DownvoteCount: downvotes,
		NetScore:      upvotes - downvotes,
	}

	// Resolve caller's current vote (best-effort, no error if account missing)
	account, err := s.accountRepo.GetByUserId(ctx, userId)
	if err == nil && account != nil {
		myVote, vErr := s.voteRepo.GetByAccountAndTarget(ctx, account.EngagementAccountId, target.EngagementTargetId)
		if vErr == nil && myVote != nil && myVote.RevokedAt == nil {
			stats.MyVoteValue = &myVote.VoteValue
		}
	}

	return stats, nil
}
