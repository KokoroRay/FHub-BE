package domain

import "time"

// ProcessReputationEventRequest represents the incoming payload for processing a reputation event
type ProcessReputationEventRequest struct {
	UserId              int64   `json:"user_id"`
	RuleCode            string  `json:"rule_code"`
	VoteId              *int64  `json:"vote_id,omitempty"`     // Foreign key to Interaction.Votes
	SourceType          *string `json:"source_type,omitempty"` // e.g. "Article", "Comment", "Vote", "System"
	SourceId            *int64  `json:"source_id,omitempty"`
	PointsDeltaOverride *int    `json:"points_delta_override,omitempty"`
	Description         *string `json:"description,omitempty"`
}

// ReputationTransactionResponse represents the output of a recorded transaction
type ReputationTransactionResponse struct {
	TransactionId int64      `json:"transaction_id"`
	UserId        int64      `json:"user_id"`
	AccountId     int64      `json:"account_id"`
	RuleCode      string     `json:"rule_code"`
	RuleName      string     `json:"rule_name"`
	VoteId        *int64     `json:"vote_id,omitempty"`
	SourceType    *string    `json:"source_type,omitempty"`
	SourceId      *int64     `json:"source_id,omitempty"`
	PointsDelta   int        `json:"points_delta"`
	NewReputation int        `json:"new_reputation"`
	Description   *string    `json:"description,omitempty"`
	CreatedAt     time.Time  `json:"created_at"`
	ReversedAt    *time.Time `json:"reversed_at,omitempty"`
}

// ReputationRuleResponse represents rule details (for List and Detail endpoints)
type ReputationRuleResponse struct {
	RuleId           int64      `json:"rule_id"`
	RuleCode         string     `json:"rule_code"`
	RuleName         string     `json:"rule_name"`
	EventType        string     `json:"event_type"`
	PointsDelta      int        `json:"points_delta"`
	DailyLimit       *int       `json:"daily_limit,omitempty"`
	Description      *string    `json:"description,omitempty"`
	IsActive         bool       `json:"is_active"`
	CreatedByStaffId *int64     `json:"created_by_staff_id,omitempty"`
	UpdatedByStaffId *int64     `json:"updated_by_staff_id,omitempty"`
	CreatedAt        time.Time  `json:"created_at"`
	UpdatedAt        time.Time  `json:"updated_at"`
}

// ReputationRulesListParams holds all query parameters for listing reputation rules
type ReputationRulesListParams struct {
	// Filters
	IsActive  *bool  // nil = all, true = active only, false = inactive only
	EventType string // exact match, empty = no filter
	Keyword   string // ILIKE search on RuleCode OR RuleName, empty = no filter
	// Pagination
	Page     int // 1-based, default 1
	PageSize int // default 20, max 100
	// Sort
	SortBy  string // rule_id | rule_code | rule_name | event_type | points_delta | created_at | updated_at
	SortDir string // "asc" | "desc", default "asc"
}

// PagedReputationRulesResult wraps a paginated list of rules
type PagedReputationRulesResult struct {
	Data     []ReputationRuleResponse `json:"data"`
	Total    int64                    `json:"total"`
	Page     int                      `json:"page"`
	PageSize int                      `json:"page_size"`
}

// CreateReputationRuleRequest represents admin payload to configure a new rule
type CreateReputationRuleRequest struct {
	RuleCode    string  `json:"rule_code"`
	ActionCode  string  `json:"actionCode"`
	RuleName    string  `json:"rule_name"`
	ActionName  string  `json:"actionName"`
	EventType   string  `json:"event_type"`
	Category    string  `json:"category"`
	PointsDelta int     `json:"points_delta"`
	PointDelta  int     `json:"pointDelta"`
	DailyLimit  *int    `json:"daily_limit,omitempty"`
	DailyCap    *int    `json:"dailyCap,omitempty"`
	Description *string `json:"description,omitempty"`
	IsActive    *bool   `json:"is_active,omitempty"`
}

// UpdateReputationRuleRequest represents admin payload to update an existing rule
type UpdateReputationRuleRequest struct {
	RuleName    string  `json:"rule_name"`
	ActionName  string  `json:"actionName"`
	EventType   string  `json:"event_type"`
	Category    string  `json:"category"`
	PointsDelta int     `json:"points_delta"`
	PointDelta  int     `json:"pointDelta"`
	DailyLimit  *int    `json:"daily_limit,omitempty"`
	DailyCap    *int    `json:"dailyCap,omitempty"`
	Description *string `json:"description,omitempty"`
	IsActive    *bool   `json:"is_active,omitempty"`
}

// EngagementAccountResponse represents karma account status
type EngagementAccountResponse struct {
	AccountId       int64     `json:"account_id"`
	UserId          int64     `json:"user_id"`
	ReputationScore int       `json:"reputation_score"`
	IsActive        bool      `json:"is_active"`
	CreatedAt       time.Time `json:"created_at"`
	UpdatedAt       time.Time `json:"updated_at"`
}

// ReputationHistoryResponse represents paginated list of transactions
type ReputationHistoryResponse struct {
	UserId       int64                           `json:"user_id"`
	CurrentScore int                             `json:"current_score"`
	Total        int64                           `json:"total"`
	Transactions []ReputationTransactionResponse `json:"transactions"`
}
