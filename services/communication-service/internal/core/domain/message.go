package domain

import "time"

type Message struct {
	MessageID      int       `json:"message_id" gorm:"primaryKey;autoIncrement;column:message_id"`
	ConversationID int       `json:"conversation_id" gorm:"not null;column:conversation_id;index"`
	SenderID       int       `json:"sender_id" gorm:"not null;column:sender_id;index"`
	Content        string    `json:"content" gorm:"type:text;not null;column:content"`
	CreatedAt      time.Time `json:"created_at" gorm:"not null;column:created_at;default:CURRENT_TIMESTAMP"`
}

func (Message) TableName() string {
	return "Message"
}
