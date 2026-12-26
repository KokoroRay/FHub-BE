package services_test

import (
	"context"
	"errors"
	"testing"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/services"
)

type MockVoteRepo struct {
	getVotesResult        []domain.Vote
	getVotesErr           error
	getByAccTargetResult  *domain.Vote
	getByAccTargetErr     error
	createErr             error
	updateErr             error
	countUpvotes          int64
	countDownvotes        int64
	countErr              error
	lastCreatedVote       *domain.Vote
	lastUpdatedVote       *domain.Vote
}

func (m *MockVoteRepo) GetVotesByAccountId(ctx context.Context, accountId int64) ([]domain.Vote, error) {
	return m.getVotesResult, m.getVotesErr
}

func (m *MockVoteRepo) GetByAccountAndTarget(ctx context.Context, accountId int64, targetId int64) (*domain.Vote, error) {
	return m.getByAccTargetResult, m.getByAccTargetErr
}

func (m *MockVoteRepo) Create(ctx context.Context, vote *domain.Vote) error {
	if m.createErr != nil {
		return m.createErr
	}
	vote.VoteId = 1
	m.lastCreatedVote = vote
	return nil
}

func (m *MockVoteRepo) UpdateVote(ctx context.Context, vote *domain.Vote) error {
	if m.updateErr != nil {
		return m.updateErr
	}
	m.lastUpdatedVote = vote
	return nil
}

func (m *MockVoteRepo) CountByTargetAndValue(ctx context.Context, targetId int64, voteValue int16) (int64, error) {
	if m.countErr != nil {
		return 0, m.countErr
	}
	if voteValue == 1 {
		return m.countUpvotes, nil
	}
	return m.countDownvotes, nil
}

type MockTargetRepo struct {
	targetResult *domain.EngagementTarget
	targetErr    error
	createErr    error
}

func (m *MockTargetRepo) GetByExternalIdAndType(ctx context.Context, externalTargetId int64, targetType string) (*domain.EngagementTarget, error) {
	return m.targetResult, m.targetErr
}

func (m *MockTargetRepo) Create(ctx context.Context, target *domain.EngagementTarget) error {
	if m.createErr != nil {
		return m.createErr
	}
	target.EngagementTargetId = 100
	return nil
}

type MockAccountRepo struct {
	accountResult *domain.EngagementAccount
	accountErr    error
	createErr     error
}

func (m *MockAccountRepo) GetByUserId(ctx context.Context, userId int64) (*domain.EngagementAccount, error) {
	return m.accountResult, m.accountErr
}
func (m *MockAccountRepo) GetById(ctx context.Context, accountId int64) (*domain.EngagementAccount, error) {
	return m.accountResult, m.accountErr
}
func (m *MockAccountRepo) Create(ctx context.Context, account *domain.EngagementAccount) error {
	if m.createErr != nil {
		return m.createErr
	}
	account.EngagementAccountId = 10
	return nil
}
func (m *MockAccountRepo) Update(ctx context.Context, account *domain.EngagementAccount) error {
	return nil
}
func (m *MockAccountRepo) UpdateScore(ctx context.Context, accountId int64, delta int) (*domain.EngagementAccount, error) {
	return m.accountResult, nil
}

func TestVoteService_GetUserVoteHistory(t *testing.T) {
	ctx := context.Background()

	t.Run("AccountRepo Error", func(t *testing.T) {
		accRepo := &MockAccountRepo{accountErr: errors.New("db error")}
		svc := services.NewVoteService(&MockVoteRepo{}, accRepo, &MockTargetRepo{})

		_, err := svc.GetUserVoteHistory(ctx, 1)
		if err != domain.ErrInternal {
			t.Errorf("expected ErrInternal, got %v", err)
		}
	})

	t.Run("Account Not Found returns empty", func(t *testing.T) {
		accRepo := &MockAccountRepo{accountResult: nil}
		svc := services.NewVoteService(&MockVoteRepo{}, accRepo, &MockTargetRepo{})

		votes, err := svc.GetUserVoteHistory(ctx, 1)
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if len(votes) != 0 {
			t.Errorf("expected 0 votes, got %d", len(votes))
		}
	})

	t.Run("Account Found returns votes", func(t *testing.T) {
		accRepo := &MockAccountRepo{accountResult: &domain.EngagementAccount{EngagementAccountId: 5}}
		voteRepo := &MockVoteRepo{
			getVotesResult: []domain.Vote{
				{VoteId: 1, VoteValue: 1},
				{VoteId: 2, VoteValue: -1},
			},
		}
		svc := services.NewVoteService(voteRepo, accRepo, &MockTargetRepo{})

		votes, err := svc.GetUserVoteHistory(ctx, 1)
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if len(votes) != 2 {
			t.Errorf("expected 2 votes, got %d", len(votes))
		}
	})
}

func TestVoteService_ProcessVote(t *testing.T) {
	ctx := context.Background()

	t.Run("Invalid Input - Invalid Target Type", func(t *testing.T) {
		svc := services.NewVoteService(&MockVoteRepo{}, &MockAccountRepo{}, &MockTargetRepo{})
		req := domain.ProcessVoteRequest{TargetType: "INVALID", TargetId: 1, VoteValue: 1}

		_, err := svc.ProcessVote(ctx, 1, req)
		if err == nil {
			t.Errorf("expected validation error for invalid target type")
		}
	})

	t.Run("Inactive Account returns error", func(t *testing.T) {
		accRepo := &MockAccountRepo{accountResult: &domain.EngagementAccount{EngagementAccountId: 1, IsActive: false}}
		svc := services.NewVoteService(&MockVoteRepo{}, accRepo, &MockTargetRepo{})
		req := domain.ProcessVoteRequest{TargetType: "ARTICLE", TargetId: 1, VoteValue: 1}

		_, err := svc.ProcessVote(ctx, 1, req)
		if err != domain.ErrAccountDeactivated {
			t.Errorf("expected ErrAccountDeactivated, got %v", err)
		}
	})

	t.Run("Fresh Upvote creates new vote", func(t *testing.T) {
		accRepo := &MockAccountRepo{accountResult: &domain.EngagementAccount{EngagementAccountId: 1, IsActive: true}}
		targetRepo := &MockTargetRepo{targetResult: &domain.EngagementTarget{EngagementTargetId: 100}}
		voteRepo := &MockVoteRepo{getByAccTargetResult: nil}
		svc := services.NewVoteService(voteRepo, accRepo, targetRepo)

		req := domain.ProcessVoteRequest{TargetType: "ARTICLE", TargetId: 50, VoteValue: 1}
		res, err := svc.ProcessVote(ctx, 1, req)
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if res.VoteValue != 1 {
			t.Errorf("expected VoteValue 1, got %d", res.VoteValue)
		}
		if voteRepo.lastCreatedVote == nil {
			t.Errorf("expected Create to be called on voteRepo")
		}
	})

	t.Run("Toggle Off existing active vote", func(t *testing.T) {
		accRepo := &MockAccountRepo{accountResult: &domain.EngagementAccount{EngagementAccountId: 1, IsActive: true}}
		targetRepo := &MockTargetRepo{targetResult: &domain.EngagementTarget{EngagementTargetId: 100}}
		existingVote := &domain.Vote{VoteId: 1, VoteValue: 1, RevokedAt: nil}
		voteRepo := &MockVoteRepo{getByAccTargetResult: existingVote}
		svc := services.NewVoteService(voteRepo, accRepo, targetRepo)

		req := domain.ProcessVoteRequest{TargetType: "ARTICLE", TargetId: 50, VoteValue: 1}
		res, err := svc.ProcessVote(ctx, 1, req)
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if res.RevokedAt == nil {
			t.Errorf("expected vote to be revoked (toggled off)")
		}
		if voteRepo.lastUpdatedVote == nil {
			t.Errorf("expected UpdateVote to be called")
		}
	})

	t.Run("Change vote direction from Up to Down", func(t *testing.T) {
		accRepo := &MockAccountRepo{accountResult: &domain.EngagementAccount{EngagementAccountId: 1, IsActive: true}}
		targetRepo := &MockTargetRepo{targetResult: &domain.EngagementTarget{EngagementTargetId: 100}}
		existingVote := &domain.Vote{VoteId: 1, VoteValue: 1, RevokedAt: nil}
		voteRepo := &MockVoteRepo{getByAccTargetResult: existingVote}
		svc := services.NewVoteService(voteRepo, accRepo, targetRepo)

		req := domain.ProcessVoteRequest{TargetType: "ARTICLE", TargetId: 50, VoteValue: -1}
		res, err := svc.ProcessVote(ctx, 1, req)
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if res.VoteValue != -1 {
			t.Errorf("expected VoteValue changed to -1, got %d", res.VoteValue)
		}
	})

	t.Run("Reactivate previously revoked vote", func(t *testing.T) {
		accRepo := &MockAccountRepo{accountResult: &domain.EngagementAccount{EngagementAccountId: 1, IsActive: true}}
		targetRepo := &MockTargetRepo{targetResult: &domain.EngagementTarget{EngagementTargetId: 100}}
		now := time.Now().Add(-time.Hour)
		existingVote := &domain.Vote{VoteId: 1, VoteValue: -1, RevokedAt: &now}
		voteRepo := &MockVoteRepo{getByAccTargetResult: existingVote}
		svc := services.NewVoteService(voteRepo, accRepo, targetRepo)

		req := domain.ProcessVoteRequest{TargetType: "ARTICLE", TargetId: 50, VoteValue: 1}
		res, err := svc.ProcessVote(ctx, 1, req)
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if res.RevokedAt != nil {
			t.Errorf("expected RevokedAt to be nil on reactivation")
		}
		if res.VoteValue != 1 {
			t.Errorf("expected VoteValue 1, got %d", res.VoteValue)
		}
	})

	t.Run("Self-vote blocked when target OwnerUserId matches voter", func(t *testing.T) {
		ownerId := int64(42)
		accRepo := &MockAccountRepo{accountResult: &domain.EngagementAccount{EngagementAccountId: 1, UserId: ownerId, IsActive: true}}
		targetRepo := &MockTargetRepo{targetResult: &domain.EngagementTarget{EngagementTargetId: 100, OwnerUserId: &ownerId}}
		voteRepo := &MockVoteRepo{}
		svc := services.NewVoteService(voteRepo, accRepo, targetRepo)

		req := domain.ProcessVoteRequest{TargetType: "ANSWER", TargetId: 50, VoteValue: 1}
		_, err := svc.ProcessVote(ctx, ownerId, req)
		if !errors.Is(err, domain.ErrSelfVoteNotAllowed) {
			t.Errorf("expected ErrSelfVoteNotAllowed, got %v", err)
		}
		if voteRepo.lastCreatedVote != nil {
			t.Errorf("expected no vote to be created on self-vote attempt")
		}
	})

	t.Run("Self-vote blocked when request OwnerUserId matches voter", func(t *testing.T) {
		ownerId := int64(77)
		svc := services.NewVoteService(&MockVoteRepo{}, &MockAccountRepo{}, &MockTargetRepo{})
		req := domain.ProcessVoteRequest{TargetType: "QUESTION", TargetId: 51, VoteValue: 1, OwnerUserId: &ownerId}

		_, err := svc.ProcessVote(ctx, ownerId, req)
		if !errors.Is(err, domain.ErrSelfVoteNotAllowed) {
			t.Errorf("expected ErrSelfVoteNotAllowed, got %v", err)
		}
	})
}

func TestVoteService_RemoveVote(t *testing.T) {
	ctx := context.Background()

	t.Run("Invalid Target ID returns error", func(t *testing.T) {
		svc := services.NewVoteService(&MockVoteRepo{}, &MockAccountRepo{}, &MockTargetRepo{})
		err := svc.RemoveVote(ctx, 1, "ARTICLE", 0)
		if err != domain.ErrInvalidInput {
			t.Errorf("expected ErrInvalidInput, got %v", err)
		}
	})

	t.Run("Account not found returns ErrNotFound", func(t *testing.T) {
		accRepo := &MockAccountRepo{accountResult: nil}
		svc := services.NewVoteService(&MockVoteRepo{}, accRepo, &MockTargetRepo{})
		err := svc.RemoveVote(ctx, 1, "ARTICLE", 10)
		if err != domain.ErrNotFound {
			t.Errorf("expected ErrNotFound, got %v", err)
		}
	})

	t.Run("Target not found returns ErrNotFound", func(t *testing.T) {
		accRepo := &MockAccountRepo{accountResult: &domain.EngagementAccount{EngagementAccountId: 1}}
		targetRepo := &MockTargetRepo{targetResult: nil}
		svc := services.NewVoteService(&MockVoteRepo{}, accRepo, targetRepo)
		err := svc.RemoveVote(ctx, 1, "ARTICLE", 10)
		if err != domain.ErrNotFound {
			t.Errorf("expected ErrNotFound, got %v", err)
		}
	})

	t.Run("Vote not found returns ErrNotFound", func(t *testing.T) {
		accRepo := &MockAccountRepo{accountResult: &domain.EngagementAccount{EngagementAccountId: 1}}
		targetRepo := &MockTargetRepo{targetResult: &domain.EngagementTarget{EngagementTargetId: 100}}
		voteRepo := &MockVoteRepo{getByAccTargetResult: nil}
		svc := services.NewVoteService(voteRepo, accRepo, targetRepo)
		err := svc.RemoveVote(ctx, 1, "ARTICLE", 10)
		if err != domain.ErrNotFound {
			t.Errorf("expected ErrNotFound, got %v", err)
		}
	})

	t.Run("Success revokes vote", func(t *testing.T) {
		accRepo := &MockAccountRepo{accountResult: &domain.EngagementAccount{EngagementAccountId: 1}}
		targetRepo := &MockTargetRepo{targetResult: &domain.EngagementTarget{EngagementTargetId: 100}}
		existingVote := &domain.Vote{VoteId: 1, VoteValue: 1}
		voteRepo := &MockVoteRepo{getByAccTargetResult: existingVote}
		svc := services.NewVoteService(voteRepo, accRepo, targetRepo)

		err := svc.RemoveVote(ctx, 1, "ARTICLE", 10)
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if existingVote.RevokedAt == nil {
			t.Errorf("expected vote to be revoked")
		}
	})
}

func TestVoteService_GetVoteStats(t *testing.T) {
	ctx := context.Background()

	t.Run("Target not found returns zeroes", func(t *testing.T) {
		targetRepo := &MockTargetRepo{targetResult: nil}
		svc := services.NewVoteService(&MockVoteRepo{}, &MockAccountRepo{}, targetRepo)

		stats, err := svc.GetVoteStats(ctx, 1, "ARTICLE", 50)
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if stats.NetScore != 0 || stats.UpvoteCount != 0 || stats.DownvoteCount != 0 {
			t.Errorf("expected all zeroes, got %+v", stats)
		}
	})

	t.Run("Target found returns correct stats and user vote", func(t *testing.T) {
		targetRepo := &MockTargetRepo{targetResult: &domain.EngagementTarget{EngagementTargetId: 100}}
		accRepo := &MockAccountRepo{accountResult: &domain.EngagementAccount{EngagementAccountId: 1}}
		voteRepo := &MockVoteRepo{
			countUpvotes:   10,
			countDownvotes: 3,
			getByAccTargetResult: &domain.Vote{
				VoteId:    1,
				VoteValue: 1,
				RevokedAt: nil,
			},
		}
		svc := services.NewVoteService(voteRepo, accRepo, targetRepo)

		stats, err := svc.GetVoteStats(ctx, 1, "ARTICLE", 50)
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if stats.UpvoteCount != 10 {
			t.Errorf("expected 10 upvotes, got %d", stats.UpvoteCount)
		}
		if stats.DownvoteCount != 3 {
			t.Errorf("expected 3 downvotes, got %d", stats.DownvoteCount)
		}
		if stats.NetScore != 7 {
			t.Errorf("expected net score 7, got %d", stats.NetScore)
		}
		if stats.MyVoteValue == nil || *stats.MyVoteValue != 1 {
			t.Errorf("expected MyVoteValue 1, got %v", stats.MyVoteValue)
		}
	})
}
