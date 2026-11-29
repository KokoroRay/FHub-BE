package domain

import "time"

// Follow biểu diễn mối quan hệ theo dõi giữa tài khoản người dùng và đối tượng mục tiêu
type Follow struct {
	FollowId            int64              `json:"follow_id" gorm:"primaryKey;autoIncrement;column:FollowId"`
	EngagementTargetId  int64              `json:"engagement_target_id" gorm:"not null;uniqueIndex:uq_follows_engagementaccountid_engagementtargetid,priority:2;column:EngagementTargetId"`
	EngagementAccountId int64              `json:"engagement_account_id" gorm:"not null;uniqueIndex:uq_follows_engagementaccountid_engagementtargetid,priority:1;column:EngagementAccountId"`
	CreatedAt           time.Time          `json:"created_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:CreatedAt"`
	UnfollowedAt        *time.Time         `json:"unfollowed_at,omitempty" gorm:"type:timestamp;column:UnfollowedAt"`
	EngagementTarget    *EngagementTarget  `json:"engagement_target,omitempty" gorm:"foreignKey:EngagementTargetId;references:EngagementTargetId;belongsTo"`
	EngagementAccount   *EngagementAccount `json:"engagement_account,omitempty" gorm:"foreignKey:EngagementAccountId;references:EngagementAccountId;belongsTo"`
}
