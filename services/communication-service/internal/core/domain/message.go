package domain

import "time"

type Message struct {
	MessageID      int        `json:"message_id" gorm:"primaryKey;autoIncrement;column:messageid"`
	ConversationID int        `json:"conversation_id" gorm:"not null;column:conversationid;index"`
	SenderID       int        `json:"sender_id" gorm:"not null;column:senderid"`
	Content        string     `json:"content" gorm:"type:text;not null;column:content"`
	MessageType    string     `json:"message_type" gorm:"type:varchar(20);not null;default:'TEXT';column:messagetype"`
	CreatedAt      time.Time  `json:"created_at" gorm:"not null;column:createdat;default:CURRENT_TIMESTAMP"`
	UpdatedAt      *time.Time `json:"updated_at" gorm:"column:updatedat"`
	RemovedAt      *time.Time `json:"removed_at" gorm:"column:removedat"`
}

func (Message) TableName() string {
	return "communication_message"
}
