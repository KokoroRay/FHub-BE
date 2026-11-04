package repositories

import (
	"context"
	"errors"
	"time"

	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"gorm.io/gorm"
)

type messageRepository struct {
	db *gorm.DB
}

// NewMessageRepository khá»Ÿi táº¡o instance cá»§a messageRepository.
func NewMessageRepository(db *gorm.DB) ports.IMessageRepository {
	return &messageRepository{db: db}
}

// CreateMessage lÆ°u tin nháº¯n má»›i vÃ  cáº­p nháº­t LastMessageAt cá»§a cuá»™c trÃ² chuyá»‡n trong má»™t transaction.
func (r *messageRepository) CreateMessage(ctx context.Context, msg *domain.Message) error {
	now := time.Now()
	msg.SentAt = now
	msg.Status = "SENT"

	return r.db.WithContext(ctx).Transaction(func(tx *gorm.DB) error {
		if err := tx.Create(msg).Error; err != nil {
			return err
		}

		// Re-activate conversation for any participant who previously deleted/hidden the conversation
		if err := tx.Model(&domain.ConversationParticipant{}).
			Where("\"ConversationId\" = ? AND \"LeftAt\" IS NOT NULL", msg.ConversationId).
			Update("LeftAt", nil).Error; err != nil {
			return err
		}

		return tx.Model(&domain.Conversation{}).
			Where("\"ConversationId\" = ?", msg.ConversationId).
			Update("LastMessageAt", now).Error
	})
}

// ListMessages láº¥y danh sÃ¡ch tin nháº¯n theo thá»© tá»± thá»i gian tÄƒng dáº§n (chronological order).
func (r *messageRepository) ListMessages(ctx context.Context, conversationId int64, pageNumber, pageSize int) ([]*domain.Message, int64, error) {
	if pageNumber < 1 {
		pageNumber = 1
	}
	if pageSize < 1 || pageSize > 100 {
		pageSize = 50
	}
	offset := (pageNumber - 1) * pageSize

	var total int64
	baseQuery := r.db.WithContext(ctx).
		Model(&domain.Message{}).
		Where("\"ConversationId\" = ?", conversationId)

	if err := baseQuery.Count(&total).Error; err != nil {
		return nil, 0, err
	}

	var messages []*domain.Message
	err := baseQuery.
		Order("\"SentAt\" ASC").
		Offset(offset).
		Limit(pageSize).
		Find(&messages).Error
	if err != nil {
		return nil, 0, err
	}

	return messages, total, nil
}

// GetMessageByID tÃ¬m tin nháº¯n theo MessageId.
func (r *messageRepository) GetMessageByID(ctx context.Context, messageId int64) (*domain.Message, error) {
	var msg domain.Message
	err := r.db.WithContext(ctx).
		Where("\"MessageId\" = ?", messageId).
		First(&msg).Error
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, gorm.ErrRecordNotFound
		}
		return nil, err
	}
	return &msg, nil
}

// SoftDeleteMessage Ä‘Ã¡nh dáº¥u tin nháº¯n bá»‹ thu há»“i (DeletedAt = NOW(), Status = 'DELETED').
func (r *messageRepository) SoftDeleteMessage(ctx context.Context, messageId int64, senderAccountId int64) error {
	now := time.Now()
	res := r.db.WithContext(ctx).
		Model(&domain.Message{}).
		Where("\"MessageId\" = ? AND \"SenderAccountId\" = ? AND \"DeletedAt\" IS NULL", messageId, senderAccountId).
		Updates(map[string]interface{}{
			"DeletedAt": &now,
			"Status":    "DELETED",
		})
	if res.Error != nil {
		return res.Error
	}
	if res.RowsAffected == 0 {
		return gorm.ErrRecordNotFound
	}
	return nil
}

// UpdateLastReadAt cáº­p nháº­t thá»i Ä‘iá»ƒm Ä‘á»c tin nháº¯n cá»§a thÃ nh viÃªn trong cuá»™c trÃ² chuyá»‡n.
func (r *messageRepository) UpdateLastReadAt(ctx context.Context, conversationId int64, accountId int64) error {
	now := time.Now()
	return r.db.WithContext(ctx).
		Model(&domain.ConversationParticipant{}).
		Where("\"ConversationId\" = ? AND \"CommunicationAccountId\" = ? AND \"LeftAt\" IS NULL", conversationId, accountId).
		Update("LastReadAt", &now).Error
}

// UpdateLastMessageAt cáº­p nháº­t thá»i Ä‘iá»ƒm tin nháº¯n cuá»‘i cÃ¹ng cá»§a cuá»™c trÃ² chuyá»‡n.
func (r *messageRepository) UpdateLastMessageAt(ctx context.Context, conversationId int64, sentAt time.Time) error {
	return r.db.WithContext(ctx).
		Model(&domain.Conversation{}).
		Where("\"ConversationId\" = ?", conversationId).
		Update("LastMessageAt", sentAt).Error
}
