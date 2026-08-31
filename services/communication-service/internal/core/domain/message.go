package domain

import (
	"time"
)

type Message struct {
	ID             string    `json:"id" gorm:"primaryKey;type:varchar(64)"`
	ConversationID string    `json:"conversation_id" gorm:"type:varchar(64);index"`
	SenderID       string    `json:"sender_id" gorm:"type:varchar(64);index"`
	Content        string    `json:"content" gorm:"type:text"`
	CreatedAt      time.Time `json:"created_at"`
}
