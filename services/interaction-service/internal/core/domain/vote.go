package domain

import "time"

// Vote biểu diễn lượt bình chọn (upvote/downvote) của người dùng trên một đối tượng nội dung
type Vote struct {
	VoteId              int64              `json:"vote_id" gorm:"primaryKey;autoIncrement;column:VoteId"`
	EngagementTargetId  int64              `json:"engagement_target_id" gorm:"not null;uniqueIndex:uq_votes_engagementaccountid_engagementtargetid,priority:2;column:EngagementTargetId"`
	EngagementAccountId int64              `json:"engagement_account_id" gorm:"not null;uniqueIndex:uq_votes_engagementaccountid_engagementtargetid,priority:1;column:EngagementAccountId"`
	VoteValue           int16              `json:"vote_value" gorm:"type:smallint;not null;column:VoteValue"`
	CreatedAt           time.Time          `json:"created_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:CreatedAt"`
	UpdatedAt           time.Time          `json:"updated_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:UpdatedAt"`
	RevokedAt           *time.Time         `json:"revoked_at,omitempty" gorm:"type:timestamp;column:RevokedAt"`
	EngagementTarget    *EngagementTarget  `json:"engagement_target,omitempty" gorm:"foreignKey:EngagementTargetId;references:EngagementTargetId;belongsTo"`
	EngagementAccount   *EngagementAccount `json:"engagement_account,omitempty" gorm:"foreignKey:EngagementAccountId;references:EngagementAccountId;belongsTo"`
}
