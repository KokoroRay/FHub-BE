package domain

import "time"

// UserBadge biểu diễn bản ghi huy hiệu (Badge) đã được trao cho một tài khoản người dùng
type UserBadge struct {
	UserBadgeId         int64              `json:"user_badge_id" gorm:"primaryKey;autoIncrement;column:UserBadgeId"`
	BadgeId             int64              `json:"badge_id" gorm:"not null;uniqueIndex:uq_userbadges_engagementaccountid_badgeid,priority:2;column:BadgeId"`
	EngagementAccountId int64              `json:"engagement_account_id" gorm:"not null;uniqueIndex:uq_userbadges_engagementaccountid_badgeid,priority:1;column:EngagementAccountId"`
	AwardReason         *string            `json:"award_reason,omitempty" gorm:"type:varchar(500);column:AwardReason"`
	AwardedAt           time.Time          `json:"awarded_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:AwardedAt"`
	RevokedAt           *time.Time         `json:"revoked_at,omitempty" gorm:"type:timestamp;column:RevokedAt"`
	Badge               *Badge             `json:"badge,omitempty" gorm:"foreignKey:BadgeId;references:BadgeId;belongsTo"`
	EngagementAccount   *EngagementAccount `json:"engagement_account,omitempty" gorm:"foreignKey:EngagementAccountId;references:EngagementAccountId;belongsTo"`
}
