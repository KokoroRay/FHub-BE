package domain

import "time"

// BadgeResponse represents badge information
type BadgeResponse struct {
	BadgeId          int64     `json:"badge_id"`
	BadgeCode        string    `json:"badge_code"`
	BadgeName        string    `json:"badge_name"`
	Description      *string   `json:"description,omitempty"`
	IconUrl          *string   `json:"icon_url,omitempty"`
	CriteriaType     string    `json:"criteria_type"`
	CriteriaValue    int       `json:"criteria_value"`
	IsActive         bool      `json:"is_active"`
	CreatedByStaffId *int64    `json:"created_by_staff_id,omitempty"`
	UpdatedByStaffId *int64    `json:"updated_by_staff_id,omitempty"`
	CreatedAt        time.Time `json:"created_at"`
	UpdatedAt        time.Time `json:"updated_at"`
}

// BadgeListParams holds query parameters for listing badges
type BadgeListParams struct {
	// Filters
	IsActive     *bool  // nil = all, true = active only, false = inactive only
	CriteriaType string // exact match, empty = no filter
	Keyword      string // ILIKE search on BadgeCode OR BadgeName, empty = no filter
	// Pagination
	Page     int // 1-based, default 1
	PageSize int // default 20, max 100
	// Sort
	SortBy  string // badge_id | badge_code | badge_name | criteria_type | criteria_value | created_at | updated_at
	SortDir string // "asc" | "desc", default "asc"
}

// PagedBadgesResult wraps a paginated list of badges
type PagedBadgesResult struct {
	Data     []BadgeResponse `json:"data"`
	Total    int64           `json:"total"`
	Page     int             `json:"page"`
	PageSize int             `json:"page_size"`
}

// UserBadgeResponse represents an awarded badge to a user
type UserBadgeResponse struct {
	UserBadgeId int64      `json:"user_badge_id"`
	UserId      int64      `json:"user_id"`
	BadgeId     int64      `json:"badge_id"`
	BadgeCode   string     `json:"badge_code"`
	BadgeName   string     `json:"badge_name"`
	Description *string    `json:"description,omitempty"`
	IconUrl     *string    `json:"icon_url,omitempty"`
	AwardReason *string    `json:"award_reason,omitempty"`
	AwardedAt   time.Time  `json:"awarded_at"`
	RevokedAt   *time.Time `json:"revoked_at,omitempty"`
}

// CreateBadgeRequest represents admin payload to define a new badge
type CreateBadgeRequest struct {
	BadgeCode       string  `json:"badge_code"`
	Code            string  `json:"code"`
	BadgeName       string  `json:"badge_name"`
	Name            string  `json:"name"`
	Description     *string `json:"description,omitempty"`
	IconUrl         *string `json:"icon_url,omitempty"`
	Icon            *string `json:"icon,omitempty"`
	CriteriaType    string  `json:"criteria_type"` // e.g. "KARMA_THRESHOLD", "MANUAL_AWARD", "UPVOTES_RECEIVED"
	TriggerCriteria string  `json:"triggerCriteria"`
	CriteriaValue   int     `json:"criteria_value"`
	PointValue      int     `json:"pointValue"`
	Tier            string  `json:"tier,omitempty"`
	Category        string  `json:"category,omitempty"`
	IsActive        *bool   `json:"is_active,omitempty"`
}

// UpdateBadgeRequest represents admin payload to update an existing badge
type UpdateBadgeRequest struct {
	BadgeName       string  `json:"badge_name"`
	Name            string  `json:"name"`
	Description     *string `json:"description,omitempty"`
	IconUrl         *string `json:"icon_url,omitempty"`
	Icon            *string `json:"icon,omitempty"`
	CriteriaType    string  `json:"criteria_type"`
	TriggerCriteria string  `json:"triggerCriteria"`
	CriteriaValue   int     `json:"criteria_value"`
	PointValue      int     `json:"pointValue"`
	Tier            string  `json:"tier,omitempty"`
	Category        string  `json:"category,omitempty"`
	IsActive        *bool   `json:"is_active,omitempty"`
}

// AwardBadgeRequest represents admin manual badge awarding
type AwardBadgeRequest struct {
	UserId      int64   `json:"user_id"`
	BadgeCode   string  `json:"badge_code"`
	AwardReason *string `json:"award_reason,omitempty"`
}

// RevokeBadgeRequest represents admin manual badge revocation
type RevokeBadgeRequest struct {
	UserBadgeId int64   `json:"user_badge_id"`
	Reason      *string `json:"reason,omitempty"`
}

// BadgeEvaluationResult represents summary returned after evaluating badge criteria
type BadgeEvaluationResult struct {
	UserId           int64               `json:"user_id"`
	CurrentKarma     int                 `json:"current_karma"`
	EvaluatedBadges  int                 `json:"evaluated_badges"`
	NewBadgesAwarded []UserBadgeResponse `json:"new_badges_awarded"`
}
