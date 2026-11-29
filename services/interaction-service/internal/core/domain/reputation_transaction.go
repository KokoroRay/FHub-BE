package domain

import "time"

// ReputationTransaction biểu diễn lịch sử một giao dịch cộng/trừ điểm uy tín (Karma)
type ReputationTransaction struct {
	ReputationTransactionId int64              `json:"reputation_transaction_id" gorm:"primaryKey;autoIncrement;column:ReputationTransactionId"`
	VoteId                  *int64             `json:"vote_id,omitempty" gorm:"column:VoteId"`
	ReputationRuleId        int64              `json:"reputation_rule_id" gorm:"not null;column:ReputationRuleId"`
	EngagementAccountId     int64              `json:"engagement_account_id" gorm:"not null;column:EngagementAccountId"`
	SourceType              *string            `json:"source_type,omitempty" gorm:"type:varchar(50);column:SourceType"`
	SourceId                *int64             `json:"source_id,omitempty" gorm:"column:SourceId"`
	PointsDelta             int                `json:"points_delta" gorm:"not null;column:PointsDelta"`
	Description             *string            `json:"description,omitempty" gorm:"type:varchar(500);column:Description"`
	CreatedAt               time.Time          `json:"created_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:CreatedAt"`
	ReversedAt              *time.Time         `json:"reversed_at,omitempty" gorm:"type:timestamp;column:ReversedAt"`
	Vote                    *Vote              `json:"vote,omitempty" gorm:"foreignKey:VoteId;references:VoteId;belongsTo"`
	ReputationRule          *ReputationRule    `json:"reputation_rule,omitempty" gorm:"foreignKey:ReputationRuleId;references:ReputationRuleId;belongsTo"`
	EngagementAccount       *EngagementAccount `json:"engagement_account,omitempty" gorm:"foreignKey:EngagementAccountId;references:EngagementAccountId;belongsTo"`
}
