package domain

import "time"

type Vote struct {
	VoteID      int       `json:"vote_id" gorm:"primaryKey;autoIncrement;column:vote_id"`
	UserID      int       `json:"user_id" gorm:"not null;column:user_id;index"`
	ContentType string    `json:"content_type" gorm:"type:varchar(50);not null;column:content_type"`
	ContentID   int       `json:"content_id" gorm:"not null;column:content_id;index"`
	VoteType    string    `json:"vote_type" gorm:"type:varchar(20);not null;column:vote_type"`
	CreatedAt   time.Time `json:"created_at" gorm:"not null;column:created_at;default:CURRENT_TIMESTAMP"`
}

func (Vote) TableName() string {
	return "Vote"
}
