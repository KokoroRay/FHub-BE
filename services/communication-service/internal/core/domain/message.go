package domain

import "time"

// Message đại diện cho một tin nhắn được gửi trong cuộc hội thoại
type Message struct {
	MessageId       int64                 `json:"message_id" gorm:"primaryKey;autoIncrement;column:MessageId"`
	ConversationId  int64                 `json:"conversation_id" gorm:"not null;column:ConversationId"`
	SenderAccountId int64                 `json:"sender_account_id" gorm:"not null;column:SenderAccountId"`
	MessageType     string                `json:"message_type" gorm:"type:varchar(30);not null;default:'TEXT';column:MessageType"`
	Body            *string               `json:"body,omitempty" gorm:"type:text;column:Body"`
	AttachmentUrl   *string               `json:"attachment_url,omitempty" gorm:"type:varchar(1000);column:AttachmentUrl"`
	Status          string                `json:"status" gorm:"type:varchar(30);not null;default:'SENT';column:Status"`
	SentAt          time.Time             `json:"sent_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:SentAt"`
	EditedAt        *time.Time            `json:"edited_at,omitempty" gorm:"type:timestamp;column:EditedAt"`
	DeletedAt       *time.Time            `json:"deleted_at,omitempty" gorm:"type:timestamp;column:DeletedAt"`
	Conversation    *Conversation         `json:"conversation,omitempty" gorm:"foreignKey:ConversationId;references:ConversationId;belongsTo"`
	SenderAccount   *CommunicationAccount `json:"sender_account,omitempty" gorm:"foreignKey:SenderAccountId;references:CommunicationAccountId;belongsTo"`
}
