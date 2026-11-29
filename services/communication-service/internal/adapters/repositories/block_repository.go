package repositories

import (
	"context"
	"errors"
	"time"

	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"gorm.io/gorm"
)

// blockRepository triển khai thao tác cơ sở dữ liệu cho quan hệ chặn người dùng qua GORM.
type blockRepository struct {
	db *gorm.DB
}

// NewBlockRepository khởi tạo instance của blockRepository.
func NewBlockRepository(db *gorm.DB) ports.IBlockRepository {
	return &blockRepository{db: db}
}

// GetAccountByUserID tìm tài khoản theo UserId từ Identity service.
func (r *blockRepository) GetAccountByUserID(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
	var account domain.CommunicationAccount
	err := r.db.WithContext(ctx).
		Where("\"UserId\" = ?", userID).
		Where("\"IsActive\" = ?", true).
		First(&account).Error
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, gorm.ErrRecordNotFound
		}
		return nil, err
	}
	return &account, nil
}

// GetOrCreateAccountByUserID tìm tài khoản theo UserId; nếu chưa có thì tự động khởi tạo.
func (r *blockRepository) GetOrCreateAccountByUserID(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
	acc, err := r.GetAccountByUserID(ctx, userID)
	if err == nil {
		return acc, nil
	}
	if !errors.Is(err, gorm.ErrRecordNotFound) {
		return nil, err
	}

	// Auto-provision tài khoản mới cho User nếu chưa có trong CommunicationAccounts
	now := time.Now()
	newAccount := domain.CommunicationAccount{
		UserId:                    &userID,
		AllowDirectMessages:       true,
		EmailNotificationsEnabled: true,
		PushNotificationsEnabled:  true,
		IsActive:                  true,
		CreatedAt:                 now,
		UpdatedAt:                 now,
	}

	if err := r.db.WithContext(ctx).Create(&newAccount).Error; err != nil {
		// Tránh race condition nếu có request khác vừa tạo cùng lúc
		return r.GetAccountByUserID(ctx, userID)
	}

	return &newAccount, nil
}

// GetAccountByID tìm tài khoản theo CommunicationAccountId.
func (r *blockRepository) GetAccountByID(ctx context.Context, accountID int64) (*domain.CommunicationAccount, error) {
	var account domain.CommunicationAccount
	err := r.db.WithContext(ctx).
		Where("\"CommunicationAccountId\" = ?", accountID).
		Where("\"IsActive\" = ?", true).
		First(&account).Error
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, gorm.ErrRecordNotFound
		}
		return nil, err
	}
	return &account, nil
}

// GetBlock tìm kiếm bản ghi chặn cụ thể giữa 2 tài khoản (kể cả đã unblock).
func (r *blockRepository) GetBlock(ctx context.Context, blockerAccountId, blockedAccountId int64) (*domain.UserBlock, error) {
	var block domain.UserBlock
	err := r.db.WithContext(ctx).
		Where("\"BlockerAccountId\" = ? AND \"BlockedAccountId\" = ?", blockerAccountId, blockedAccountId).
		First(&block).Error
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, gorm.ErrRecordNotFound
		}
		return nil, err
	}
	return &block, nil
}

// GetBlockByID tìm kiếm bản ghi chặn theo Primary Key.
func (r *blockRepository) GetBlockByID(ctx context.Context, blockID int64) (*domain.UserBlock, error) {
	var block domain.UserBlock
	err := r.db.WithContext(ctx).
		Where("\"UserBlockId\" = ?", blockID).
		First(&block).Error
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, gorm.ErrRecordNotFound
		}
		return nil, err
	}
	return &block, nil
}

// ListBlockedUsers lấy danh sách tài khoản đang bị chặn bởi blocker (UnblockedAt IS NULL).
func (r *blockRepository) ListBlockedUsers(ctx context.Context, blockerAccountId int64, pageNumber, pageSize int) ([]*domain.UserBlock, int64, error) {
	if pageNumber < 1 {
		pageNumber = 1
	}
	if pageSize < 1 || pageSize > 100 {
		pageSize = 20
	}
	offset := (pageNumber - 1) * pageSize

	var total int64
	baseQuery := r.db.WithContext(ctx).
		Model(&domain.UserBlock{}).
		Where("\"BlockerAccountId\" = ? AND \"UnblockedAt\" IS NULL", blockerAccountId)

	if err := baseQuery.Count(&total).Error; err != nil {
		return nil, 0, err
	}

	var blocks []*domain.UserBlock
	err := baseQuery.
		Preload("BlockedAccount").
		Order("\"CreatedAt\" DESC").
		Offset(offset).
		Limit(pageSize).
		Find(&blocks).Error
	if err != nil {
		return nil, 0, err
	}

	return blocks, total, nil
}

// CreateBlock thêm mới một bản ghi chặn.
func (r *blockRepository) CreateBlock(ctx context.Context, block *domain.UserBlock) error {
	return r.db.WithContext(ctx).Create(block).Error
}

// ReactivateBlock kích hoạt lại việc chặn cho bản ghi đã từng unblock trước đó.
func (r *blockRepository) ReactivateBlock(ctx context.Context, blockerAccountId, blockedAccountId int64, reason *string) (*domain.UserBlock, error) {
	now := time.Now()
	err := r.db.WithContext(ctx).
		Model(&domain.UserBlock{}).
		Where("\"BlockerAccountId\" = ? AND \"BlockedAccountId\" = ?", blockerAccountId, blockedAccountId).
		Updates(map[string]interface{}{
			"UnblockedAt": nil,
			"Reason":      reason,
			"CreatedAt":   now,
		}).Error
	if err != nil {
		return nil, err
	}

	return r.GetBlock(ctx, blockerAccountId, blockedAccountId)
}

// UnblockUser cập nhật UnblockedAt = NOW() cho bản ghi chặn theo targetID (BlockedAccountId hoặc UserBlockId).
func (r *blockRepository) UnblockUser(ctx context.Context, blockerAccountId, targetID int64) error {
	now := time.Now()
	res := r.db.WithContext(ctx).
		Model(&domain.UserBlock{}).
		Where("\"BlockerAccountId\" = ? AND (\"BlockedAccountId\" = ? OR \"UserBlockId\" = ?) AND \"UnblockedAt\" IS NULL",
			blockerAccountId, targetID, targetID).
		Update("UnblockedAt", &now)
	if res.Error != nil {
		return res.Error
	}
	if res.RowsAffected == 0 {
		return gorm.ErrRecordNotFound
	}
	return nil
}

// IsBlockedBidirectional kiểm tra xem có quan hệ chặn 2 chiều đang hoạt động giữa 2 tài khoản không.
func (r *blockRepository) IsBlockedBidirectional(ctx context.Context, accountId1, accountId2 int64) (bool, error) {
	var count int64
	err := r.db.WithContext(ctx).
		Model(&domain.UserBlock{}).
		Where("\"UnblockedAt\" IS NULL AND ((\"BlockerAccountId\" = ? AND \"BlockedAccountId\" = ?) OR (\"BlockerAccountId\" = ? AND \"BlockedAccountId\" = ?))",
			accountId1, accountId2, accountId2, accountId1).
		Count(&count).Error
	if err != nil {
		return false, err
	}
	return count > 0, nil
}
