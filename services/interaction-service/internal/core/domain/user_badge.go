package domain

import "time"

type UserBadge struct {
	UserBadgeID int       `json:"user_badge_id" gorm:"primaryKey;autoIncrement;column:user_badge_id"`
	BadgeID     int       `json:"badge_id" gorm:"not null;column:badge_id;index"`
	UserID      int       `json:"user_id" gorm:"not null;column:user_id;index"`
	AwardedAt   time.Time `json:"awarded_at" gorm:"not null;column:awarded_at;default:CURRENT_TIMESTAMP"`
}

func (UserBadge) TableName() string {
	return "UserBadge"
}
