package domain

import "time"

type Endorsement struct {
	EndorsementID int       `json:"endorsement_id" gorm:"primaryKey;autoIncrement;column:endorsement_id"`
	UserID        int       `json:"user_id" gorm:"not null;column:user_id;index"`
	ContentType   string    `json:"content_type" gorm:"type:varchar(50);not null;column:content_type"`
	ContentID     int       `json:"content_id" gorm:"not null;column:content_id;index"`
	CreatedAt     time.Time `json:"created_at" gorm:"not null;column:created_at;default:CURRENT_TIMESTAMP"`
}

func (Endorsement) TableName() string {
	return "Endorsement"
}
