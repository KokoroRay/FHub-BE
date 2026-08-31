package domain

import "time"

type Notification struct {
	NotificationID int       `json:"notification_id" gorm:"primaryKey;autoIncrement;column:notification_id"`
	UserID         int       `json:"user_id" gorm:"not null;column:user_id;index"`
	Title          string    `json:"title" gorm:"type:varchar(255);not null;column:title"`
	Content        string    `json:"content" gorm:"type:text;not null;column:content"`
	IsRead         bool      `json:"is_read" gorm:"not null;default:false;column:is_read"`
	CreatedAt      time.Time `json:"created_at" gorm:"not null;column:created_at;default:CURRENT_TIMESTAMP"`
}

func (Notification) TableName() string {
	return "Notification"
}
