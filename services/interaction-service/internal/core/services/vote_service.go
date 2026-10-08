package services

import (
	"context"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
)

type voteService struct {
	voteRepo    ports.IVoteRepository
	accountRepo ports.IEngagementAccountRepository
}

func NewVoteService(vr ports.IVoteRepository, ar ports.IEngagementAccountRepository) ports.IVoteService {
	return &voteService{
		voteRepo:    vr,
		accountRepo: ar,
	}
}

func (s *voteService) GetUserVoteHistory(ctx context.Context, userId int64) ([]domain.Vote, error) {
	account, err := s.accountRepo.GetByUserId(ctx, userId)
	if err != nil {
		return nil, domain.ErrNotFound
	}
	if account == nil {
		return nil, domain.ErrNotFound
	}

	votes, err := s.voteRepo.GetVotesByAccountId(ctx, account.EngagementAccountId)
	if err != nil {
		return nil, err
	}
	return votes, nil
}
