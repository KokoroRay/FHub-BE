package services

import (
	"context"
	"errors"
	"fmt"

	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/pkg/logger"
	"gorm.io/gorm"
)

/*
LUỒNG DỮ LIỆU CONVERSATION SERVICE (TỪ TRÊN XUỐNG DƯỚI):
1. Nhận `userID` và request đã validate từ `ConversationHandler`.
2. Gọi `blockRepo` (`IBlockRepository`) để resolve `CommunicationAccount` của người tạo & đối phương và kiểm tra trạng thái chặn 2 chiều.
3. Gọi `convRepo` (`IConversationRepository`) để đọc/tạo cuộc trò chuyện & danh sách thành viên trong PostgreSQL (schema `"Communication"`).
4. Tổng hợp thành `ConversationDetailResult` và trả ngược về `ConversationHandler`.
*/

// conversationService triển khai nghiệp vụ quản lý cuộc hội thoại trực tiếp.
type conversationService struct {
	convRepo  ports.IConversationRepository
	blockRepo ports.IBlockRepository
}

// NewConversationService khởi tạo service quản lý cuộc trò chuyện.
func NewConversationService(
	convRepo ports.IConversationRepository,
	blockRepo ports.IBlockRepository,
) ports.IConversationService {
	return &conversationService{
		convRepo:  convRepo,
		blockRepo: blockRepo,
	}
}

// buildConversationDetail hỗ trợ chuyển đổi entity Conversation thành ConversationDetailResult kèm kiểm tra chặn.
func (s *conversationService) buildConversationDetail(
	ctx context.Context,
	conv *domain.Conversation,
	currentAccountId int64,
) (*ports.ConversationDetailResult, error) {
	participants, err := s.convRepo.GetParticipantsByConversationID(ctx, conv.ConversationId)
	if err != nil {
		return nil, fmt.Errorf("fetching participants: %w", err)
	}

	partSummaries := make([]*ports.ParticipantSummary, 0, len(participants))
	var otherAccountId int64
	for _, p := range participants {
		ps := &ports.ParticipantSummary{
			ConversationParticipantId: p.ConversationParticipantId,
			CommunicationAccountId:    p.CommunicationAccountId,
			JoinedAt:                  p.JoinedAt,
			LastReadAt:                p.LastReadAt,
			IsMuted:                   p.IsMuted,
		}
		if p.CommunicationAccount != nil {
			ps.UserId = p.CommunicationAccount.UserId
			ps.StaffId = p.CommunicationAccount.StaffId
			ps.LastSeenAt = p.CommunicationAccount.LastSeenAt
			ps.AllowDirectMessages = p.CommunicationAccount.AllowDirectMessages
		}
		partSummaries = append(partSummaries, ps)

		if p.CommunicationAccountId != currentAccountId {
			otherAccountId = p.CommunicationAccountId
		}
	}

	isBlocked := false
	if otherAccountId > 0 {
		blocked, err := s.blockRepo.IsBlockedBidirectional(ctx, currentAccountId, otherAccountId)
		if err == nil && blocked {
			isBlocked = true
		}
	}

	return &ports.ConversationDetailResult{
		ConversationId:   conv.ConversationId,
		ConversationType: conv.ConversationType,
		Title:            conv.Title,
		IsActive:         conv.IsActive,
		CreatedAt:        conv.CreatedAt,
		UpdatedAt:        conv.UpdatedAt,
		LastMessageAt:    conv.LastMessageAt,
		Participants:     partSummaries,
		IsBlocked:        isBlocked,
	}, nil
}

// CreateConversation khởi tạo cuộc trò chuyện 1-1 riêng tư.
func (s *conversationService) CreateConversation(
	ctx context.Context,
	userID int64,
	req ports.CreateConversationRequest,
) (*ports.ConversationDetailResult, error) {
	creatorAcc, err := s.blockRepo.GetOrCreateAccountByUserID(ctx, userID)
	if err != nil {
		return nil, fmt.Errorf("resolving creator account: %w", err)
	}

	var targetAcc *domain.CommunicationAccount
	if req.TargetAccountId != nil && *req.TargetAccountId > 0 {
		targetAcc, err = s.blockRepo.GetAccountByID(ctx, *req.TargetAccountId)
	} else if req.TargetUserId != nil && *req.TargetUserId > 0 {
		targetAcc, err = s.blockRepo.GetOrCreateAccountByUserID(ctx, *req.TargetUserId)
	} else {
		return nil, ErrTargetNotFound
	}

	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, ErrTargetNotFound
		}
		return nil, fmt.Errorf("resolving target account: %w", err)
	}

	// Không cho phép tự tạo hội thoại với chính mình
	if creatorAcc.CommunicationAccountId == targetAcc.CommunicationAccountId {
		return nil, ErrCannotMessageSelf
	}

	// Kiểm tra chặn 2 chiều (BR-36)
	isBlocked, err := s.blockRepo.IsBlockedBidirectional(ctx, creatorAcc.CommunicationAccountId, targetAcc.CommunicationAccountId)
	if err != nil {
		logger.Error(fmt.Sprintf("IsBlockedBidirectional check failed | err: %v", err))
		return nil, fmt.Errorf("checking block status: %w", err)
	}
	if isBlocked {
		return nil, ErrUserBlocked
	}

	// Kiểm tra cài đặt cho phép nhận tin nhắn trực tiếp của người nhận
	if !targetAcc.AllowDirectMessages {
		return nil, ErrDirectMessageDisabled
	}

	// Chống trùng lặp hội thoại 1-1: Nếu đã có thì tái sử dụng
	existingConv, err := s.convRepo.FindDirectConversationBetween(ctx, creatorAcc.CommunicationAccountId, targetAcc.CommunicationAccountId)
	if err == nil && existingConv != nil {
		return s.buildConversationDetail(ctx, existingConv, creatorAcc.CommunicationAccountId)
	}

	// Tạo hội thoại mới
	newConv := domain.Conversation{
		CreatedByAccountId: creatorAcc.CommunicationAccountId,
		ConversationType:   "DIRECT",
		IsActive:           true,
	}

	created, err := s.convRepo.CreateDirectConversation(
		ctx,
		&newConv,
		[]int64{creatorAcc.CommunicationAccountId, targetAcc.CommunicationAccountId},
	)
	if err != nil {
		logger.Error(fmt.Sprintf("CreateDirectConversation failed | creator: %d | target: %d | err: %v",
			creatorAcc.CommunicationAccountId, targetAcc.CommunicationAccountId, err))
		return nil, fmt.Errorf("creating conversation: %w", err)
	}

	return s.buildConversationDetail(ctx, created, creatorAcc.CommunicationAccountId)
}

// ListConversations xem danh sách cuộc trò chuyện cá nhân.
func (s *conversationService) ListConversations(
	ctx context.Context,
	userID int64,
	pageNumber, pageSize int,
) (*ports.ConversationListResult, error) {
	userAcc, err := s.blockRepo.GetOrCreateAccountByUserID(ctx, userID)
	if err != nil {
		return nil, fmt.Errorf("resolving account: %w", err)
	}

	items, total, err := s.convRepo.ListConversationsForAccount(ctx, userAcc.CommunicationAccountId, pageNumber, pageSize)
	if err != nil {
		logger.Error(fmt.Sprintf("ListConversationsForAccount failed | accountID: %d | err: %v", userAcc.CommunicationAccountId, err))
		return nil, fmt.Errorf("listing conversations: %w", err)
	}

	return &ports.ConversationListResult{
		Items:      items,
		TotalCount: total,
		PageNumber: pageNumber,
		PageSize:   pageSize,
	}, nil
}

// GetConversationDetail xem chi tiết cuộc trò chuyện.
func (s *conversationService) GetConversationDetail(
	ctx context.Context,
	userID int64,
	conversationId int64,
) (*ports.ConversationDetailResult, error) {
	userAcc, err := s.blockRepo.GetOrCreateAccountByUserID(ctx, userID)
	if err != nil {
		return nil, fmt.Errorf("resolving account: %w", err)
	}

	// Kiểm tra quyền thành viên (BR-35)
	isPart, err := s.convRepo.IsParticipant(ctx, conversationId, userAcc.CommunicationAccountId)
	if err != nil {
		return nil, fmt.Errorf("checking participant status: %w", err)
	}
	if !isPart {
		return nil, ErrNotParticipant
	}

	conv, err := s.convRepo.GetConversationByID(ctx, conversationId)
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, ErrConversationNotFound
		}
		return nil, fmt.Errorf("fetching conversation: %w", err)
	}

	return s.buildConversationDetail(ctx, conv, userAcc.CommunicationAccountId)
}
// DeleteConversation ẩn hoặc rời khỏi một cuộc trò chuyện đối với tài khoản hiện tại.
func (s *conversationService) DeleteConversation(ctx context.Context, userID int64, conversationId int64) error {
	acc, err := s.blockRepo.GetOrCreateAccountByUserID(ctx, userID)
	if err != nil {
		return err
	}
	return s.convRepo.DeleteConversationForAccount(ctx, conversationId, acc.CommunicationAccountId)
}

// ClearAllConversations ẩn hoặc xóa toàn bộ danh sách hội thoại đối với tài khoản hiện tại.
func (s *conversationService) ClearAllConversations(ctx context.Context, userID int64) error {
	acc, err := s.blockRepo.GetOrCreateAccountByUserID(ctx, userID)
	if err != nil {
		return err
	}
	return s.convRepo.ClearAllConversationsForAccount(ctx, acc.CommunicationAccountId)
}

