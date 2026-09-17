package domain

import "time"

type UserBadge struct {
	UserBadgeID        int       `json:"user_badge_id" gorm:"primaryKey;autoIncrement;column:userbadgeid"`
	BadgeID            int       `json:"badge_id" gorm:"not null;column:badgeid;index"`
	KarmaTransactionID *int      `json:"karma_transaction_id" gorm:"column:karmatransactionid;index"`
	UserID             int       `json:"user_id" gorm:"not null;column:userid;index"`
	AwardedAt          time.Time `json:"awarded_at" gorm:"not null;column:awardedat;default:CURRENT_TIMESTAMP"`
}

func (UserBadge) TableName() string {
	return "interaction_userbadge"
}
