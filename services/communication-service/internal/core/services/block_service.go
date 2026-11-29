package services

import (
	"context"
	"errors"
	"fmt"
	"time"

	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/pkg/logger"
	"gorm.io/gorm"
)

// blockService triển khai nghiệp vụ quản lý chặn và bỏ chặn người dùng.
type blockService struct {
	repo ports.IBlockRepository
}

// NewBlockService khởi tạo service quản lý Chặn/Bỏ chặn người dùng.
func NewBlockService(repo ports.IBlockRepository) ports.IBlockService {
	return &blockService{repo: repo}
}

// ListBlockedUsers lấy danh sách tài khoản mà người dùng đang chặn.
func (s *blockService) ListBlockedUsers(ctx context.Context, userID int64, pageNumber, pageSize int) (*ports.BlockedUserListResult, error) {
	blockerAcc, err := s.repo.GetOrCreateAccountByUserID(ctx, userID)
	if err != nil {
		logger.Error(fmt.Sprintf("ListBlockedUsers resolveAccount failed | userID: %d | err: %v", userID, err))
		return nil, fmt.Errorf("resolving account: %w", err)
	}

	blocks, total, err := s.repo.ListBlockedUsers(ctx, blockerAcc.CommunicationAccountId, pageNumber, pageSize)
	if err != nil {
		logger.Error(fmt.Sprintf("ListBlockedUsers repo failed | accountID: %d | err: %v", blockerAcc.CommunicationAccountId, err))
		return nil, fmt.Errorf("listing blocked users: %w", err)
	}

	items := make([]*ports.BlockedUserItem, 0, len(blocks))
	for _, b := range blocks {
		item := &ports.BlockedUserItem{
			UserBlockId:      b.UserBlockId,
			BlockerAccountId: b.BlockerAccountId,
			BlockedAccountId: b.BlockedAccountId,
			Reason:           b.Reason,
			CreatedAt:        b.CreatedAt,
			UnblockedAt:      b.UnblockedAt,
		}
		if b.BlockedAccount != nil {
			item.BlockedUserId = b.BlockedAccount.UserId
			item.BlockedStaffId = b.BlockedAccount.StaffId
		}
		items = append(items, item)
	}

	return &ports.BlockedUserListResult{
		Items:      items,
		TotalCount: total,
		PageNumber: pageNumber,
		PageSize:   pageSize,
	}, nil
}

// BlockUser thực hiện chặn một người dùng khác.
func (s *blockService) BlockUser(ctx context.Context, userID int64, req ports.BlockUserRequest) (*domain.UserBlock, error) {
	blockerAcc, err := s.repo.GetOrCreateAccountByUserID(ctx, userID)
	if err != nil {
		return nil, fmt.Errorf("resolving blocker account: %w", err)
	}

	var targetAcc *domain.CommunicationAccount
	if req.TargetAccountId != nil && *req.TargetAccountId > 0 {
		targetAcc, err = s.repo.GetAccountByID(ctx, *req.TargetAccountId)
	} else if req.TargetUserId != nil && *req.TargetUserId > 0 {
		targetAcc, err = s.repo.GetOrCreateAccountByUserID(ctx, *req.TargetUserId)
	} else {
		return nil, ErrTargetNotFound
	}

	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, ErrTargetNotFound
		}
		return nil, fmt.Errorf("resolving target account: %w", err)
	}

	// Không cho phép tự chặn chính mình
	if blockerAcc.CommunicationAccountId == targetAcc.CommunicationAccountId {
		return nil, ErrCannotBlockSelf
	}

	// Kiểm tra xem đã có bản ghi chặn trong DB chưa
	existing, err := s.repo.GetBlock(ctx, blockerAcc.CommunicationAccountId, targetAcc.CommunicationAccountId)
	if err == nil && existing != nil {
		if existing.UnblockedAt == nil {
			// Đang bị chặn rồi
			return existing, ErrAlreadyBlocked
		}
		// Đã từng unblock -> Tái kích hoạt lại việc chặn
		reactivated, reactErr := s.repo.ReactivateBlock(ctx, blockerAcc.CommunicationAccountId, targetAcc.CommunicationAccountId, req.Reason)
		if reactErr != nil {
			logger.Error(fmt.Sprintf("ReactivateBlock failed | blocker: %d | target: %d | err: %v",
				blockerAcc.CommunicationAccountId, targetAcc.CommunicationAccountId, reactErr))
			return nil, fmt.Errorf("reactivating block: %w", reactErr)
		}
		return reactivated, nil
	}

	newBlock := domain.UserBlock{
		BlockerAccountId: blockerAcc.CommunicationAccountId,
		BlockedAccountId: targetAcc.CommunicationAccountId,
		Reason:           req.Reason,
		CreatedAt:        time.Now(),
	}

	if err := s.repo.CreateBlock(ctx, &newBlock); err != nil {
		logger.Error(fmt.Sprintf("CreateBlock failed | blocker: %d | target: %d | err: %v",
			blockerAcc.CommunicationAccountId, targetAcc.CommunicationAccountId, err))
		return nil, fmt.Errorf("creating block: %w", err)
	}

	return &newBlock, nil
}

// UnblockUser gỡ bỏ việc chặn người dùng.
func (s *blockService) UnblockUser(ctx context.Context, userID int64, targetID int64) error {
	blockerAcc, err := s.repo.GetOrCreateAccountByUserID(ctx, userID)
	if err != nil {
		return fmt.Errorf("resolving account: %w", err)
	}

	if targetID <= 0 {
		return ErrBlockNotFound
	}

	if err := s.repo.UnblockUser(ctx, blockerAcc.CommunicationAccountId, targetID); err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return ErrBlockNotFound
		}
		logger.Error(fmt.Sprintf("UnblockUser failed | accountID: %d | targetID: %d | err: %v",
			blockerAcc.CommunicationAccountId, targetID, err))
		return fmt.Errorf("unblocking user: %w", err)
	}

	return nil
}

// IsBlockedBidirectional kiểm tra quan hệ chặn 2 chiều giữa 2 tài khoản.
func (s *blockService) IsBlockedBidirectional(ctx context.Context, accountId1, accountId2 int64) (bool, error) {
	return s.repo.IsBlockedBidirectional(ctx, accountId1, accountId2)
}
