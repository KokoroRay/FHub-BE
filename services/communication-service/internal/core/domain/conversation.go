package domain

import "time"

type Conversation struct {
	ConversationID int        `json:"conversation_id" gorm:"primaryKey;autoIncrement;column:conversation_id"`
	CreatedAt      time.Time  `json:"created_at" gorm:"not null;column:created_at;default:CURRENT_TIMESTAMP"`
	UpdatedAt      *time.Time `json:"updated_at" gorm:"column:updated_at"`
}

func (Conversation) TableName() string {
	return "Conversation"
}
