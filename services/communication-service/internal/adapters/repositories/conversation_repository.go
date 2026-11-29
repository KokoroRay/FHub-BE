package repositories

import (
	"context"
	"errors"
	"time"

	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"gorm.io/gorm"
)

// conversationRepository triển khai thao tác cơ sở dữ liệu cho cuộc hội thoại qua GORM.
type conversationRepository struct {
	db *gorm.DB
}

// NewConversationRepository khởi tạo conversationRepository.
func NewConversationRepository(db *gorm.DB) ports.IConversationRepository {
	return &conversationRepository{db: db}
}

// FindDirectConversationBetween tìm cuộc trò chuyện DIRECT giữa 2 tài khoản nếu đã tồn tại.
func (r *conversationRepository) FindDirectConversationBetween(ctx context.Context, accountId1, accountId2 int64) (*domain.Conversation, error) {
	var conv domain.Conversation
	err := r.db.WithContext(ctx).
		Table("\"Communication\".\"Conversations\" AS c").
		Joins("JOIN \"Communication\".\"ConversationParticipants\" AS cp1 ON cp1.\"ConversationId\" = c.\"ConversationId\" AND cp1.\"CommunicationAccountId\" = ? AND cp1.\"LeftAt\" IS NULL", accountId1).
		Joins("JOIN \"Communication\".\"ConversationParticipants\" AS cp2 ON cp2.\"ConversationId\" = c.\"ConversationId\" AND cp2.\"CommunicationAccountId\" = ? AND cp2.\"LeftAt\" IS NULL", accountId2).
		Where("c.\"ConversationType\" = 'DIRECT' AND c.\"IsActive\" = TRUE").
		First(&conv).Error
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, gorm.ErrRecordNotFound
		}
		return nil, err
	}
	return &conv, nil
}

// CreateDirectConversation tạo cuộc trò chuyện mới kèm 2 thành viên trong một transaction.
func (r *conversationRepository) CreateDirectConversation(ctx context.Context, conv *domain.Conversation, participantAccountIds []int64) (*domain.Conversation, error) {
	now := time.Now()
	conv.ConversationType = "DIRECT"
	conv.IsActive = true
	conv.CreatedAt = now
	conv.UpdatedAt = now

	err := r.db.WithContext(ctx).Transaction(func(tx *gorm.DB) error {
		if err := tx.Create(conv).Error; err != nil {
			return err
		}

		for _, accID := range participantAccountIds {
			participant := domain.ConversationParticipant{
				ConversationId:         conv.ConversationId,
				CommunicationAccountId: accID,
				JoinedAt:               now,
				IsMuted:                false,
			}
			if err := tx.Create(&participant).Error; err != nil {
				return err
			}
		}
		return nil
	})

	if err != nil {
		return nil, err
	}
	return conv, nil
}

// conversationWithRead kết hợp thông tin hội thoại với thời điểm đọc cuối của thành viên.
type conversationWithRead struct {
	domain.Conversation
	LastReadAt *time.Time `gorm:"column:LastReadAt"`
}

// ListConversationsForAccount lấy danh sách cuộc trò chuyện phân trang của một tài khoản.
func (r *conversationRepository) ListConversationsForAccount(ctx context.Context, accountId int64, pageNumber, pageSize int) ([]*ports.ConversationSummaryItem, int64, error) {
	if pageNumber < 1 {
		pageNumber = 1
	}
	if pageSize < 1 || pageSize > 100 {
		pageSize = 20
	}
	offset := (pageNumber - 1) * pageSize

	var total int64
	countErr := r.db.WithContext(ctx).
		Table("\"Communication\".\"Conversations\" AS c").
		Joins("JOIN \"Communication\".\"ConversationParticipants\" AS cp ON cp.\"ConversationId\" = c.\"ConversationId\"").
		Where("cp.\"CommunicationAccountId\" = ? AND cp.\"LeftAt\" IS NULL AND c.\"IsActive\" = TRUE", accountId).
		Count(&total).Error
	if countErr != nil {
		return nil, 0, countErr
	}

	var rows []conversationWithRead
	err := r.db.WithContext(ctx).
		Table("\"Communication\".\"Conversations\" AS c").
		Select("c.*, cp.\"LastReadAt\" AS \"LastReadAt\"").
		Joins("JOIN \"Communication\".\"ConversationParticipants\" AS cp ON cp.\"ConversationId\" = c.\"ConversationId\"").
		Where("cp.\"CommunicationAccountId\" = ? AND cp.\"LeftAt\" IS NULL AND c.\"IsActive\" = TRUE", accountId).
		Order("c.\"LastMessageAt\" DESC NULLS LAST, c.\"CreatedAt\" DESC").
		Offset(offset).
		Limit(pageSize).
		Find(&rows).Error
	if err != nil {
		return nil, 0, err
	}

	results := make([]*ports.ConversationSummaryItem, 0, len(rows))
	for _, row := range rows {
		item := &ports.ConversationSummaryItem{
			ConversationId:   row.ConversationId,
			ConversationType: row.ConversationType,
			Title:            row.Title,
			IsActive:         row.IsActive,
			LastMessageAt:    row.LastMessageAt,
			CreatedAt:        row.CreatedAt,
			UpdatedAt:        row.UpdatedAt,
		}

		// Lấy tin nhắn mới nhất trong hội thoại để làm preview
		var lastMsg domain.Message
		msgErr := r.db.WithContext(ctx).
			Where("\"ConversationId\" = ?", row.ConversationId).
			Order("\"SentAt\" DESC").
			First(&lastMsg).Error
		if msgErr == nil {
			if lastMsg.DeletedAt != nil {
				revoked := "[Tin nhắn đã được thu hồi]"
				item.LastMessageBody = &revoked
			} else if lastMsg.Body != nil && *lastMsg.Body != "" {
				item.LastMessageBody = lastMsg.Body
			} else if lastMsg.MessageType == "GIF" {
				gifSnippet := "[Ảnh GIF]"
				item.LastMessageBody = &gifSnippet
			} else if lastMsg.MessageType == "IMAGE" {
				imgSnippet := "[Hình ảnh]"
				item.LastMessageBody = &imgSnippet
			} else if lastMsg.AttachmentUrl != nil && *lastMsg.AttachmentUrl != "" {
				fileSnippet := "[Tệp đính kèm]"
				item.LastMessageBody = &fileSnippet
			} else {
				item.LastMessageBody = lastMsg.Body
			}
			item.LastMessageType = &lastMsg.MessageType
			item.LastMessageSender = &lastMsg.SenderAccountId
		}

		// Tính toán số lượng tin nhắn chưa đọc
		var unread int64
		unreadQuery := r.db.WithContext(ctx).
			Model(&domain.Message{}).
			Where("\"ConversationId\" = ? AND \"SenderAccountId\" != ? AND \"DeletedAt\" IS NULL", row.ConversationId, accountId)
		if row.LastReadAt != nil {
			unreadQuery = unreadQuery.Where("\"SentAt\" > ?", *row.LastReadAt)
		}
		if err := unreadQuery.Count(&unread).Error; err == nil {
			item.UnreadCount = unread
		}

		// Lấy thông tin đối phương trong cuộc trò chuyện 1-1
		type partWithAccount struct {
			ConversationParticipantId int64      `gorm:"column:ConversationParticipantId"`
			CommunicationAccountId    int64      `gorm:"column:CommunicationAccountId"`
			UserId                    *int64     `gorm:"column:UserId"`
			StaffId                   *int64     `gorm:"column:StaffId"`
			JoinedAt                  time.Time  `gorm:"column:JoinedAt"`
			LastReadAt                *time.Time `gorm:"column:LastReadAt"`
			LastSeenAt                *time.Time `gorm:"column:LastSeenAt"`
			AllowDirectMessages       bool       `gorm:"column:AllowDirectMessages"`
			IsMuted                   bool       `gorm:"column:IsMuted"`
		}
		var pRow partWithAccount
		partErr := r.db.WithContext(ctx).
			Table(`"Communication"."ConversationParticipants" AS cp`).
			Select(`cp."ConversationParticipantId", cp."CommunicationAccountId", cp."JoinedAt", cp."LastReadAt", cp."IsMuted", ca."UserId", ca."StaffId", ca."LastSeenAt", COALESCE(ca."AllowDirectMessages", true) AS "AllowDirectMessages"`).
			Joins(`LEFT JOIN "Communication"."CommunicationAccounts" AS ca ON ca."CommunicationAccountId" = cp."CommunicationAccountId"`).
			Where(`cp."ConversationId" = ? AND cp."CommunicationAccountId" != ? AND cp."LeftAt" IS NULL`, row.ConversationId, accountId).
			First(&pRow).Error
		if partErr == nil {
			item.OtherParticipant = &ports.ParticipantSummary{
				ConversationParticipantId: pRow.ConversationParticipantId,
				CommunicationAccountId:    pRow.CommunicationAccountId,
				UserId:                    pRow.UserId,
				StaffId:                   pRow.StaffId,
				JoinedAt:                  pRow.JoinedAt,
				LastReadAt:                pRow.LastReadAt,
				LastSeenAt:                pRow.LastSeenAt,
				AllowDirectMessages:       pRow.AllowDirectMessages,
				IsMuted:                   pRow.IsMuted,
			}
		}

		results = append(results, item)
	}

	return results, total, nil
}

// GetConversationByID lấy chi tiết cuộc trò chuyện theo ConversationId.
func (r *conversationRepository) GetConversationByID(ctx context.Context, conversationId int64) (*domain.Conversation, error) {
	var conv domain.Conversation
	err := r.db.WithContext(ctx).
		Where("\"ConversationId\" = ? AND \"IsActive\" = ?", conversationId, true).
		First(&conv).Error
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, gorm.ErrRecordNotFound
		}
		return nil, err
	}
	return &conv, nil
}

// GetParticipantsByConversationID lấy danh sách thành viên hợp lệ của cuộc trò chuyện.
func (r *conversationRepository) GetParticipantsByConversationID(ctx context.Context, conversationId int64) ([]*domain.ConversationParticipant, error) {
	var participants []*domain.ConversationParticipant
	err := r.db.WithContext(ctx).
		Preload("CommunicationAccount").
		Where("\"ConversationId\" = ? AND \"LeftAt\" IS NULL", conversationId).
		Find(&participants).Error
	if err != nil {
		return nil, err
	}
	return participants, nil
}

// IsParticipant kiểm tra xem một tài khoản có đang là thành viên hợp lệ của cuộc trò chuyện hay không.
func (r *conversationRepository) IsParticipant(ctx context.Context, conversationId int64, accountId int64) (bool, error) {
	var count int64
	err := r.db.WithContext(ctx).
		Model(&domain.ConversationParticipant{}).
		Where("\"ConversationId\" = ? AND \"CommunicationAccountId\" = ? AND \"LeftAt\" IS NULL", conversationId, accountId).
		Count(&count).Error
	if err != nil {
		return false, err
	}
	return count > 0, nil
}
// DeleteConversationForAccount ẩn cuộc trò chuyện bằng cách đánh dấu LeftAt cho thành viên.
func (r *conversationRepository) DeleteConversationForAccount(ctx context.Context, conversationId int64, accountId int64) error {
	now := time.Now()
	return r.db.WithContext(ctx).
		Model(&domain.ConversationParticipant{}).
		Where("\"ConversationId\" = ? AND \"CommunicationAccountId\" = ?", conversationId, accountId).
		Update("LeftAt", &now).Error
}

// ClearAllConversationsForAccount ẩn toàn bộ cuộc trò chuyện của tài khoản.
func (r *conversationRepository) ClearAllConversationsForAccount(ctx context.Context, accountId int64) error {
	now := time.Now()
	return r.db.WithContext(ctx).
		Model(&domain.ConversationParticipant{}).
		Where("\"CommunicationAccountId\" = ? AND \"LeftAt\" IS NULL", accountId).
		Update("LeftAt", &now).Error
}

