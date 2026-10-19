package services_test

import (
	"context"
	"errors"
	"testing"
	"time"

	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/internal/core/services"
	"gorm.io/gorm"
)

// mockBlockRepository giả lập IBlockRepository cho unit test
type mockBlockRepository struct {
	getAccountByUserIDFn         func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error)
	getOrCreateAccountByUserIDFn func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error)
	getAccountByIDFn             func(ctx context.Context, accountID int64) (*domain.CommunicationAccount, error)
	getBlockFn                   func(ctx context.Context, blockerAccountId, blockedAccountId int64) (*domain.UserBlock, error)
	getBlockByIDFn               func(ctx context.Context, blockID int64) (*domain.UserBlock, error)
	listBlockedUsersFn           func(ctx context.Context, blockerAccountId int64, pageNumber, pageSize int) ([]*domain.UserBlock, int64, error)
	createBlockFn                func(ctx context.Context, block *domain.UserBlock) error
	reactivateBlockFn            func(ctx context.Context, blockerAccountId, blockedAccountId int64, reason *string) (*domain.UserBlock, error)
	unblockUserFn                func(ctx context.Context, blockerAccountId, targetID int64) error
	isBlockedBidirectionalFn     func(ctx context.Context, accountId1, accountId2 int64) (bool, error)
}

func (m *mockBlockRepository) GetAccountByUserID(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
	if m.getAccountByUserIDFn != nil {
		return m.getAccountByUserIDFn(ctx, userID)
	}
	return nil, gorm.ErrRecordNotFound
}

func (m *mockBlockRepository) GetOrCreateAccountByUserID(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
	if m.getOrCreateAccountByUserIDFn != nil {
		return m.getOrCreateAccountByUserIDFn(ctx, userID)
	}
	return &domain.CommunicationAccount{CommunicationAccountId: userID * 10, UserId: &userID, IsActive: true}, nil
}

func (m *mockBlockRepository) GetAccountByID(ctx context.Context, accountID int64) (*domain.CommunicationAccount, error) {
	if m.getAccountByIDFn != nil {
		return m.getAccountByIDFn(ctx, accountID)
	}
	return &domain.CommunicationAccount{CommunicationAccountId: accountID, IsActive: true}, nil
}

func (m *mockBlockRepository) GetBlock(ctx context.Context, blockerAccountId, blockedAccountId int64) (*domain.UserBlock, error) {
	if m.getBlockFn != nil {
		return m.getBlockFn(ctx, blockerAccountId, blockedAccountId)
	}
	return nil, gorm.ErrRecordNotFound
}

func (m *mockBlockRepository) GetBlockByID(ctx context.Context, blockID int64) (*domain.UserBlock, error) {
	if m.getBlockByIDFn != nil {
		return m.getBlockByIDFn(ctx, blockID)
	}
	return nil, gorm.ErrRecordNotFound
}

func (m *mockBlockRepository) ListBlockedUsers(ctx context.Context, blockerAccountId int64, pageNumber, pageSize int) ([]*domain.UserBlock, int64, error) {
	if m.listBlockedUsersFn != nil {
		return m.listBlockedUsersFn(ctx, blockerAccountId, pageNumber, pageSize)
	}
	return nil, 0, nil
}

func (m *mockBlockRepository) CreateBlock(ctx context.Context, block *domain.UserBlock) error {
	if m.createBlockFn != nil {
		return m.createBlockFn(ctx, block)
	}
	return nil
}

func (m *mockBlockRepository) ReactivateBlock(ctx context.Context, blockerAccountId, blockedAccountId int64, reason *string) (*domain.UserBlock, error) {
	if m.reactivateBlockFn != nil {
		return m.reactivateBlockFn(ctx, blockerAccountId, blockedAccountId, reason)
	}
	return &domain.UserBlock{BlockerAccountId: blockerAccountId, BlockedAccountId: blockedAccountId, Reason: reason}, nil
}

func (m *mockBlockRepository) UnblockUser(ctx context.Context, blockerAccountId, targetID int64) error {
	if m.unblockUserFn != nil {
		return m.unblockUserFn(ctx, blockerAccountId, targetID)
	}
	return nil
}

func (m *mockBlockRepository) IsBlockedBidirectional(ctx context.Context, accountId1, accountId2 int64) (bool, error) {
	if m.isBlockedBidirectionalFn != nil {
		return m.isBlockedBidirectionalFn(ctx, accountId1, accountId2)
	}
	return false, nil
}

// ─────────────────────────────────────────────────────────────────────────────
// Tests for BlockService
// ─────────────────────────────────────────────────────────────────────────────

func TestBlockService_ListBlockedUsers_Success(t *testing.T) {
	targetUID := int64(2)
	repo := &mockBlockRepository{
		listBlockedUsersFn: func(ctx context.Context, blockerAccountId int64, pageNumber, pageSize int) ([]*domain.UserBlock, int64, error) {
			return []*domain.UserBlock{
				{
					UserBlockId:      1,
					BlockerAccountId: blockerAccountId,
					BlockedAccountId: 200,
					BlockedAccount:   &domain.CommunicationAccount{CommunicationAccountId: 200, UserId: &targetUID},
					CreatedAt:        time.Now(),
				},
			}, 1, nil
		},
	}
	svc := services.NewBlockService(repo)

	result, err := svc.ListBlockedUsers(context.Background(), 1, 1, 10)
	if err != nil {
		t.Fatalf("expected nil error, got: %v", err)
	}
	if result.TotalCount != 1 || len(result.Items) != 1 {
		t.Errorf("expected 1 item, got %d", len(result.Items))
	}
	if result.Items[0].BlockedAccountId != 200 {
		t.Errorf("expected blockedAccountId 200, got %d", result.Items[0].BlockedAccountId)
	}
}

func TestBlockService_BlockUser_CannotBlockSelf(t *testing.T) {
	repo := &mockBlockRepository{
		getOrCreateAccountByUserIDFn: func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100, UserId: &userID}, nil
		},
		getAccountByIDFn: func(ctx context.Context, accountID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100}, nil
		},
	}
	svc := services.NewBlockService(repo)

	targetAcc := int64(100)
	_, err := svc.BlockUser(context.Background(), 1, ports.BlockUserRequest{
		TargetAccountId: &targetAcc,
	})
	if !errors.Is(err, services.ErrCannotBlockSelf) {
		t.Fatalf("expected ErrCannotBlockSelf, got: %v", err)
	}
}

func TestBlockService_BlockUser_AlreadyBlocked(t *testing.T) {
	repo := &mockBlockRepository{
		getOrCreateAccountByUserIDFn: func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100, UserId: &userID}, nil
		},
		getAccountByIDFn: func(ctx context.Context, accountID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 200}, nil
		},
		getBlockFn: func(ctx context.Context, blockerAccountId, blockedAccountId int64) (*domain.UserBlock, error) {
			return &domain.UserBlock{
				BlockerAccountId: blockerAccountId,
				BlockedAccountId: blockedAccountId,
				UnblockedAt:      nil, // Đang bị chặn
			}, nil
		},
	}
	svc := services.NewBlockService(repo)

	targetAcc := int64(200)
	_, err := svc.BlockUser(context.Background(), 1, ports.BlockUserRequest{
		TargetAccountId: &targetAcc,
	})
	if !errors.Is(err, services.ErrAlreadyBlocked) {
		t.Fatalf("expected ErrAlreadyBlocked, got: %v", err)
	}
}

func TestBlockService_BlockUser_Reactivate(t *testing.T) {
	reactivated := false
	unblockedTime := time.Now().Add(-1 * time.Hour)
	repo := &mockBlockRepository{
		getOrCreateAccountByUserIDFn: func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100, UserId: &userID}, nil
		},
		getAccountByIDFn: func(ctx context.Context, accountID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 200}, nil
		},
		getBlockFn: func(ctx context.Context, blockerAccountId, blockedAccountId int64) (*domain.UserBlock, error) {
			return &domain.UserBlock{
				BlockerAccountId: blockerAccountId,
				BlockedAccountId: blockedAccountId,
				UnblockedAt:      &unblockedTime, // Đã từng unblock
			}, nil
		},
		reactivateBlockFn: func(ctx context.Context, blockerAccountId, blockedAccountId int64, reason *string) (*domain.UserBlock, error) {
			reactivated = true
			return &domain.UserBlock{
				BlockerAccountId: blockerAccountId,
				BlockedAccountId: blockedAccountId,
				Reason:           reason,
			}, nil
		},
	}
	svc := services.NewBlockService(repo)

	targetAcc := int64(200)
	block, err := svc.BlockUser(context.Background(), 1, ports.BlockUserRequest{
		TargetAccountId: &targetAcc,
	})
	if err != nil {
		t.Fatalf("expected nil error, got: %v", err)
	}
	if !reactivated {
		t.Errorf("expected ReactivateBlock to be called")
	}
	if block.BlockedAccountId != 200 {
		t.Errorf("expected blockedAccountId 200, got %d", block.BlockedAccountId)
	}
}

func TestBlockService_BlockUser_SuccessNew(t *testing.T) {
	created := false
	repo := &mockBlockRepository{
		getOrCreateAccountByUserIDFn: func(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 100, UserId: &userID}, nil
		},
		getAccountByIDFn: func(ctx context.Context, accountID int64) (*domain.CommunicationAccount, error) {
			return &domain.CommunicationAccount{CommunicationAccountId: 200}, nil
		},
		getBlockFn: func(ctx context.Context, blockerAccountId, blockedAccountId int64) (*domain.UserBlock, error) {
			return nil, gorm.ErrRecordNotFound
		},
		createBlockFn: func(ctx context.Context, block *domain.UserBlock) error {
			created = true
			block.UserBlockId = 10
			return nil
		},
	}
	svc := services.NewBlockService(repo)

	targetAcc := int64(200)
	reason := "Spamming in DM"
	block, err := svc.BlockUser(context.Background(), 1, ports.BlockUserRequest{
		TargetAccountId: &targetAcc,
		Reason:          &reason,
	})
	if err != nil {
		t.Fatalf("expected nil error, got: %v", err)
	}
	if !created {
		t.Errorf("expected CreateBlock to be called")
	}
	if block.UserBlockId != 10 {
		t.Errorf("expected block ID 10, got %d", block.UserBlockId)
	}
}

func TestBlockService_UnblockUser_Success(t *testing.T) {
	repo := &mockBlockRepository{
		unblockUserFn: func(ctx context.Context, blockerAccountId, targetID int64) error {
			return nil
		},
	}
	svc := services.NewBlockService(repo)

	err := svc.UnblockUser(context.Background(), 1, 200)
	if err != nil {
		t.Fatalf("expected nil error, got: %v", err)
	}
}

func TestBlockService_UnblockUser_NotFound(t *testing.T) {
	repo := &mockBlockRepository{
		unblockUserFn: func(ctx context.Context, blockerAccountId, targetID int64) error {
			return gorm.ErrRecordNotFound
		},
	}
	svc := services.NewBlockService(repo)

	err := svc.UnblockUser(context.Background(), 1, 999)
	if !errors.Is(err, services.ErrBlockNotFound) {
		t.Fatalf("expected ErrBlockNotFound, got: %v", err)
	}
}

func TestBlockService_IsBlockedBidirectional(t *testing.T) {
	repo := &mockBlockRepository{
		isBlockedBidirectionalFn: func(ctx context.Context, accountId1, accountId2 int64) (bool, error) {
			return true, nil
		},
	}
	svc := services.NewBlockService(repo)

	blocked, err := svc.IsBlockedBidirectional(context.Background(), 100, 200)
	if err != nil || !blocked {
		t.Fatalf("expected true, got %v (err: %v)", blocked, err)
	}
}
