package domain

import "time"

type Notification struct {
	NotificationID           int       `json:"notification_id" gorm:"primaryKey;autoIncrement;column:notificationid"`
	MessageID                *int      `json:"message_id" gorm:"column:messageid;index"`
	NotificationPreferenceID int       `json:"notification_preference_id" gorm:"not null;column:notificationpreferenceid;index"`
	UserID                   int       `json:"user_id" gorm:"not null;column:userid;index"`
	Title                    string    `json:"title" gorm:"type:varchar(255);not null;column:title"`
	Body                     string    `json:"body" gorm:"type:varchar(500);not null;column:body"`
	Type                     string    `json:"type" gorm:"type:varchar(50);not null;column:type"`
	IsRead                   bool      `json:"is_read" gorm:"not null;default:false;column:isread"`
	CreatedAt                time.Time `json:"created_at" gorm:"not null;column:createdat;default:CURRENT_TIMESTAMP"`
}

func (Notification) TableName() string {
	return "communication_notification"
}
