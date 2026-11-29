package domain

import "time"

// Conversation đại diện cho một cuộc hội thoại (trực tiếp hoặc nhóm) trong hệ thống
type Conversation struct {
	ConversationId     int64                 `json:"conversation_id" gorm:"primaryKey;autoIncrement;column:ConversationId"`
	CreatedByAccountId int64                 `json:"created_by_account_id" gorm:"not null;column:CreatedByAccountId"`
	ConversationType   string                `json:"conversation_type" gorm:"type:varchar(30);not null;default:'DIRECT';column:ConversationType"`
	Title              *string               `json:"title,omitempty" gorm:"type:varchar(200);column:Title"`
	IsActive           bool                  `json:"is_active" gorm:"not null;default:true;column:IsActive"`
	CreatedAt          time.Time             `json:"created_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:CreatedAt"`
	UpdatedAt          time.Time             `json:"updated_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:UpdatedAt"`
	LastMessageAt      *time.Time            `json:"last_message_at,omitempty" gorm:"type:timestamp;column:LastMessageAt"`
	CreatedByAccount   *CommunicationAccount `json:"created_by_account,omitempty" gorm:"foreignKey:CreatedByAccountId;references:CommunicationAccountId;belongsTo"`
}
