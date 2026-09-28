package domain

import "time"

type EngagementAccount struct {
	EngagementAccountId int64     `json:"engagement_account_id" gorm:"primaryKey;autoIncrement;column:EngagementAccountId"`
	UserId              int64     `json:"user_id" gorm:"not null;uniqueIndex:uq_engagementaccounts_userid;column:UserId"`
	ReputationScore     int       `json:"reputation_score" gorm:"not null;default:0;column:ReputationScore"`
	IsActive            bool      `json:"is_active" gorm:"not null;default:true;column:IsActive"`
	CreatedAt           time.Time `json:"created_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:CreatedAt"`
	UpdatedAt           time.Time `json:"updated_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:UpdatedAt"`
}
