package domain

import "time"

type ReputationRule struct {
	ReputationRuleId int64     `json:"reputation_rule_id" gorm:"primaryKey;autoIncrement;column:ReputationRuleId"`
	RuleCode         string    `json:"rule_code" gorm:"type:varchar(50);not null;uniqueIndex:uq_reputationrules_rulecode;column:RuleCode"`
	RuleName         string    `json:"rule_name" gorm:"type:varchar(150);not null;column:RuleName"`
	EventType        string    `json:"event_type" gorm:"type:varchar(50);not null;column:EventType"`
	PointsDelta      int       `json:"points_delta" gorm:"not null;column:PointsDelta"`
	DailyLimit       *int      `json:"daily_limit,omitempty" gorm:"column:DailyLimit"`
	Description      *string   `json:"description,omitempty" gorm:"type:varchar(500);column:Description"`
	IsActive         bool      `json:"is_active" gorm:"not null;default:true;column:IsActive"`
	CreatedAt        time.Time `json:"created_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:CreatedAt"`
	UpdatedAt        time.Time `json:"updated_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:UpdatedAt"`
}
