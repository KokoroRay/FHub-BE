package services

import (
	"context"
	"errors"
	"fmt"
	"strings"

	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/pkg/logger"
	"gorm.io/gorm"
)

/*
LUỒNG DỮ LIỆU MESSAGE SERVICE (TỪ TRÊN XUỐNG DƯỚI):
1. Nhận `userID`, `conversationId`, request từ `MessageHandler`.
2. Lấy tài khoản gửi qua `blockRepo`, kiểm tra quyền thành viên (`IsParticipant` - BR-35) và trạng thái cuộc trò chuyện qua `convRepo`.
3. Với chat `DIRECT`, kiểm tra chặn 2 chiều (`IsBlockedBidirectional` - BR-36) và quyền nhận DM (`AllowDirectMessages`) của đối phương.
4. Gọi `msgRepo` (`IMessageRepository`) để lưu/cập nhật tin nhắn vào PostgreSQL (schema `"Communication"`).
5. Trả `*domain.Message` (hoặc sentinel error trong `direct_message_errors.go`) ngược về `MessageHandler`.
*/

// messageService triển khai nghiệp vụ gửi, xem lịch sử và thu hồi tin nhắn.
type messageService struct {
	msgRepo   ports.IMessageRepository
	convRepo  ports.IConversationRepository
	blockRepo ports.IBlockRepository
}

// NewMessageService khởi tạo MessageService với dependency injection.
func NewMessageService(
	msgRepo ports.IMessageRepository,
	convRepo ports.IConversationRepository,
	blockRepo ports.IBlockRepository,
) ports.IMessageService {
	return &messageService{
		msgRepo:   msgRepo,
		convRepo:  convRepo,
		blockRepo: blockRepo,
	}
}

// SendMessage gửi tin nhắn mới trong cuộc trò chuyện.
func (s *messageService) SendMessage(
	ctx context.Context,
	userID int64,
	conversationId int64,
	req ports.SendMessageRequest,
) (*domain.Message, error) {
	senderAcc, err := s.blockRepo.GetOrCreateAccountByUserID(ctx, userID)
	if err != nil {
		return nil, fmt.Errorf("resolving account: %w", err)
	}

	// 1. Kiểm tra quyền thành viên (BR-35)
	isPart, err := s.convRepo.IsParticipant(ctx, conversationId, senderAcc.CommunicationAccountId)
	if err != nil {
		return nil, fmt.Errorf("checking participant status: %w", err)
	}
	if !isPart {
		return nil, ErrNotParticipant
	}

	// 2. Kiểm tra cuộc trò chuyện có đang hoạt động không
	conv, err := s.convRepo.GetConversationByID(ctx, conversationId)
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, ErrConversationNotFound
		}
		return nil, fmt.Errorf("fetching conversation: %w", err)
	}
	if !conv.IsActive {
		return nil, ErrConversationNotFound
	}

	// 3. Kiểm tra tính hợp lệ của nội dung tin nhắn
	hasBody := req.Body != nil && strings.TrimSpace(*req.Body) != ""
	hasAttachment := req.AttachmentUrl != nil && strings.TrimSpace(*req.AttachmentUrl) != ""
	if !hasBody && !hasAttachment {
		return nil, ErrMessageValidation
	}

	msgType := strings.ToUpper(strings.TrimSpace(req.MessageType))
	if msgType == "" {
		msgType = "TEXT"
	}
	if msgType != "TEXT" && msgType != "IMAGE" && msgType != "FILE" && msgType != "GIF" {
		msgType = "TEXT"
	}

	// 4. Nếu là cuộc trò chuyện 1-1 DIRECT: kiểm tra chặn 2 chiều (BR-36) và quyền riêng tư của đối phương
	if conv.ConversationType == "DIRECT" {
		participants, err := s.convRepo.GetParticipantsByConversationID(ctx, conversationId)
		if err != nil {
			return nil, fmt.Errorf("fetching participants: %w", err)
		}

		for _, p := range participants {
			if p.CommunicationAccountId != senderAcc.CommunicationAccountId {
				// Kiểm tra chặn 2 chiều
				blocked, err := s.blockRepo.IsBlockedBidirectional(ctx, senderAcc.CommunicationAccountId, p.CommunicationAccountId)
				if err != nil {
					return nil, fmt.Errorf("checking block status: %w", err)
				}
				if blocked {
					return nil, ErrUserBlocked
				}

				// Kiểm tra quyền riêng tư của đối phương
				if p.CommunicationAccount != nil && !p.CommunicationAccount.AllowDirectMessages {
					return nil, ErrDirectMessageDisabled
				}
			}
		}
	}

	// 5. Lưu tin nhắn và cập nhật LastMessageAt
	msg := domain.Message{
		ConversationId:  conversationId,
		SenderAccountId: senderAcc.CommunicationAccountId,
		MessageType:     msgType,
		Body:            req.Body,
		AttachmentUrl:   req.AttachmentUrl,
	}

	if err := s.msgRepo.CreateMessage(ctx, &msg); err != nil {
		logger.Error(fmt.Sprintf("CreateMessage failed | sender: %d | conv: %d | err: %v",
			senderAcc.CommunicationAccountId, conversationId, err))
		return nil, fmt.Errorf("creating message: %w", err)
	}

	// Cập nhật LastReadAt cho chính người gửi
	_ = s.msgRepo.UpdateLastReadAt(ctx, conversationId, senderAcc.CommunicationAccountId)

	return &msg, nil
}

// ListMessages xem lịch sử tin nhắn trong cuộc trò chuyện và tự động cập nhật LastReadAt.
func (s *messageService) ListMessages(
	ctx context.Context,
	userID int64,
	conversationId int64,
	pageNumber, pageSize int,
) (*ports.MessageListResult, error) {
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

	messages, total, err := s.msgRepo.ListMessages(ctx, conversationId, pageNumber, pageSize)
	if err != nil {
		logger.Error(fmt.Sprintf("ListMessages failed | conv: %d | err: %v", conversationId, err))
		return nil, fmt.Errorf("listing messages: %w", err)
	}

	items := make([]*ports.MessageItem, 0, len(messages))
	for _, m := range messages {
		item := &ports.MessageItem{
			MessageId:       m.MessageId,
			ConversationId:  m.ConversationId,
			SenderAccountId: m.SenderAccountId,
			MessageType:     m.MessageType,
			Body:            m.Body,
			AttachmentUrl:   m.AttachmentUrl,
			Status:          m.Status,
			SentAt:          m.SentAt,
			EditedAt:        m.EditedAt,
			DeletedAt:       m.DeletedAt,
			IsMine:          m.SenderAccountId == userAcc.CommunicationAccountId,
		}

		// Xử lý bảo mật cho tin nhắn đã bị thu hồi
		if m.DeletedAt != nil {
			revoked := "[Tin nhắn đã được thu hồi]"
			item.Body = &revoked
			item.AttachmentUrl = nil
			item.Status = "DELETED"
		}

		items = append(items, item)
	}

	// Tự động đánh dấu đã đọc bằng cách cập nhật LastReadAt của thành viên hiện tại
	_ = s.msgRepo.UpdateLastReadAt(ctx, conversationId, userAcc.CommunicationAccountId)

	return &ports.MessageListResult{
		Items:      items,
		TotalCount: total,
		PageNumber: pageNumber,
		PageSize:   pageSize,
	}, nil
}

// DeleteMessage thu hồi tin nhắn của chính mình (BR-37).
func (s *messageService) DeleteMessage(
	ctx context.Context,
	userID int64,
	conversationId int64,
	messageId int64,
) error {
	userAcc, err := s.blockRepo.GetOrCreateAccountByUserID(ctx, userID)
	if err != nil {
		return fmt.Errorf("resolving account: %w", err)
	}

	// Kiểm tra quyền thành viên (BR-35)
	isPart, err := s.convRepo.IsParticipant(ctx, conversationId, userAcc.CommunicationAccountId)
	if err != nil {
		return fmt.Errorf("checking participant status: %w", err)
	}
	if !isPart {
		return ErrNotParticipant
	}

	// Tìm tin nhắn
	msg, err := s.msgRepo.GetMessageByID(ctx, messageId)
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return ErrMessageNotFound
		}
		return fmt.Errorf("fetching message: %w", err)
	}

	if msg.ConversationId != conversationId {
		return ErrMessageNotFound
	}

	// Kiểm tra quyền sở hữu tin nhắn (BR-37)
	if msg.SenderAccountId != userAcc.CommunicationAccountId {
		return ErrUnauthorizedDelete
	}

	// Nếu đã xoá rồi thì coi như thành công (idempotent)
	if msg.DeletedAt != nil {
		return nil
	}

	// Xoá mềm (soft-delete)
	if err := s.msgRepo.SoftDeleteMessage(ctx, messageId, userAcc.CommunicationAccountId); err != nil {
		logger.Error(fmt.Sprintf("SoftDeleteMessage failed | msgID: %d | err: %v", messageId, err))
		return fmt.Errorf("deleting message: %w", err)
	}

	return nil
}
