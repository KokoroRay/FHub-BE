package domain

import "time"

type NotificationPreference struct {
	NotificationPreferenceID int        `json:"notification_preference_id" gorm:"primaryKey;autoIncrement;column:notification_preference_id"`
	UserID                   int        `json:"user_id" gorm:"not null;column:user_id;index"`
	EnableNotification       bool       `json:"enable_notification" gorm:"not null;default:true;column:enable_notification"`
	UpdatedAt                *time.Time `json:"updated_at" gorm:"column:updated_at"`
}

func (NotificationPreference) TableName() string {
	return "NotificationPreference"
}
