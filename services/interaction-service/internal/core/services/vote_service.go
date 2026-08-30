package services

import (
	"context"
	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
)

type VoteService struct {
	repo ports.IVoteRepository
}

func NewVoteService(repo ports.IVoteRepository) *VoteService {
	return &VoteService{repo: repo}
}

func (s *VoteService) CastVote(ctx context.Context, vote *domain.Vote) error {
	return s.repo.Save(ctx, vote)
}
