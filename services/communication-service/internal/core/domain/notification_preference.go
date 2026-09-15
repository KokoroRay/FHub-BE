package domain

import "time"

type NotificationPreference struct {
	NotificationPreferenceID int        `json:"notification_preference_id" gorm:"primaryKey;autoIncrement;column:notificationpreferenceid"`
	UserID                   int        `json:"user_id" gorm:"not null;uniqueIndex;column:userid"`
	EnableChatNotification   bool       `json:"enable_chat_notification" gorm:"not null;default:true;column:enablechatnotification"`
	EnableEmailNotification  bool       `json:"enable_email_notification" gorm:"not null;default:true;column:enableemailnotification"`
	EnableSystemAlert        bool       `json:"enable_system_alert" gorm:"not null;default:true;column:enablesystemalert"`
	EnableBadgeNotification  bool       `json:"enable_badge_notification" gorm:"not null;default:true;column:enablebadgenotification"`
	UpdatedAt                *time.Time `json:"updated_at" gorm:"column:updatedat"`
}

func (NotificationPreference) TableName() string {
	return "communication_notificationpreference"
}
