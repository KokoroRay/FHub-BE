package domain

import "time"

type Conversation struct {
	ConversationID int        `json:"conversation_id" gorm:"primaryKey;autoIncrement;column:conversationid"`
	UserOneID      int        `json:"user_one_id" gorm:"not null;column:useroneid;index"`
	UserTwoID      int        `json:"user_two_id" gorm:"not null;column:usertwoid;index"`
	CreatedAt      time.Time  `json:"created_at" gorm:"not null;column:createdat;default:CURRENT_TIMESTAMP"`
	UpdatedAt      *time.Time `json:"updated_at" gorm:"column:updatedat"`
}

func (Conversation) TableName() string {
	return "communication_conversation"
}
