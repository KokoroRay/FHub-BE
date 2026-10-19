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

// NewMessageRepository khởi tạo instance của messageRepository.
func NewMessageRepository(db *gorm.DB) ports.IMessageRepository {
	return &messageRepository{db: db}
}

// CreateMessage lưu tin nhắn mới và cập nhật LastMessageAt của cuộc trò chuyện trong một transaction.
func (r *messageRepository) CreateMessage(ctx context.Context, msg *domain.Message) error {
	now := time.Now()
	msg.SentAt = now
	msg.Status = "SENT"

	return r.db.WithContext(ctx).Transaction(func(tx *gorm.DB) error {
		if err := tx.Create(msg).Error; err != nil {
			return err
		}

		return tx.Model(&domain.Conversation{}).
			Where("\"ConversationId\" = ?", msg.ConversationId).
			Update("LastMessageAt", now).Error
	})
}

// ListMessages lấy danh sách tin nhắn theo thứ tự thời gian tăng dần (chronological order).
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

// GetMessageByID tìm tin nhắn theo MessageId.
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

// SoftDeleteMessage đánh dấu tin nhắn bị thu hồi (DeletedAt = NOW(), Status = 'DELETED').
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

// UpdateLastReadAt cập nhật thời điểm đọc tin nhắn của thành viên trong cuộc trò chuyện.
func (r *messageRepository) UpdateLastReadAt(ctx context.Context, conversationId int64, accountId int64) error {
	now := time.Now()
	return r.db.WithContext(ctx).
		Model(&domain.ConversationParticipant{}).
		Where("\"ConversationId\" = ? AND \"CommunicationAccountId\" = ? AND \"LeftAt\" IS NULL", conversationId, accountId).
		Update("LastReadAt", &now).Error
}

// UpdateLastMessageAt cập nhật thời điểm tin nhắn cuối cùng của cuộc trò chuyện.
func (r *messageRepository) UpdateLastMessageAt(ctx context.Context, conversationId int64, sentAt time.Time) error {
	return r.db.WithContext(ctx).
		Model(&domain.Conversation{}).
		Where("\"ConversationId\" = ?", conversationId).
		Update("LastMessageAt", sentAt).Error
}
