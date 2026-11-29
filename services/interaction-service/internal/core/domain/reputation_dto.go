package domain

import "time"

// ProcessReputationEventRequest là DTO yêu cầu xử lý một sự kiện cộng/trừ điểm uy tín (Karma)
type ProcessReputationEventRequest struct {
	UserId              int64   `json:"user_id"`
	RuleCode            string  `json:"rule_code"`
	VoteId              *int64  `json:"vote_id,omitempty"`     // Khóa ngoại tới bảng Interaction.Votes
	SourceType          *string `json:"source_type,omitempty"` // Ví dụ: "Article", "Comment", "Vote", "System"
	SourceId            *int64  `json:"source_id,omitempty"`
	PointsDeltaOverride *int    `json:"points_delta_override,omitempty"`
	Description         *string `json:"description,omitempty"`
}

// ReputationTransactionResponse là DTO trả về thông tin một giao dịch điểm uy tín đã ghi nhận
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

// ReputationRuleResponse là DTO trả về thông tin chi tiết của một quy tắc tính điểm Karma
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

// ReputationRulesListParams chứa các tham số lọc, phân trang và sắp xếp danh sách quy tắc Karma
type ReputationRulesListParams struct {
	// Bộ lọc
	IsActive  *bool  // nil = tất cả, true = đang hoạt động, false = ngừng hoạt động
	EventType string // khớp chính xác loại sự kiện, rỗng = không lọc
	Keyword   string // tìm kiếm ILIKE theo RuleCode hoặc RuleName, rỗng = không lọc
	// Phân trang
	Page     int // bắt đầu từ 1, mặc định 1
	PageSize int // mặc định 20, tối đa 100
	// Sắp xếp
	SortBy  string // rule_id | rule_code | rule_name | event_type | points_delta | created_at | updated_at
	SortDir string // "asc" | "desc", mặc định "asc"
}

// PagedReputationRulesResult là DTO trả về danh sách quy tắc Karma có phân trang
type PagedReputationRulesResult struct {
	Data     []ReputationRuleResponse `json:"data"`
	Total    int64                    `json:"total"`
	Page     int                      `json:"page"`
	PageSize int                      `json:"page_size"`
}

// CreateReputationRuleRequest là DTO yêu cầu tạo mới quy tắc tính điểm Karma từ quản trị viên
type CreateReputationRuleRequest struct {
	RuleCode         string  `json:"rule_code"`
	RuleName         string  `json:"rule_name"`
	EventType        string  `json:"event_type"`
	PointsDelta      int     `json:"points_delta"`
	DailyLimit       *int    `json:"daily_limit,omitempty"`
	Description      *string `json:"description,omitempty"`
	IsActive         *bool   `json:"is_active,omitempty"`
	CreatedByStaffId *int64  `json:"created_by_staff_id,omitempty"`
}

// UpdateReputationRuleRequest là DTO yêu cầu cập nhật quy tắc tính điểm Karma từ quản trị viên
type UpdateReputationRuleRequest struct {
	RuleName         string  `json:"rule_name"`
	PointsDelta      int     `json:"points_delta"`
	DailyLimit       *int    `json:"daily_limit,omitempty"`
	Description      *string `json:"description,omitempty"`
	IsActive         *bool   `json:"is_active,omitempty"`
	UpdatedByStaffId *int64  `json:"updated_by_staff_id,omitempty"`
}

// EngagementAccountResponse là DTO trả về trạng thái tài khoản và điểm Karma hiện tại
type EngagementAccountResponse struct {
	AccountId       int64     `json:"account_id"`
	UserId          int64     `json:"user_id"`
	ReputationScore int       `json:"reputation_score"`
	IsActive        bool      `json:"is_active"`
	CreatedAt       time.Time `json:"created_at"`
	UpdatedAt       time.Time `json:"updated_at"`
}

// ReputationHistoryResponse là DTO trả về lịch sử giao dịch Karma có phân trang
type ReputationHistoryResponse struct {
	UserId       int64                           `json:"user_id"`
	CurrentScore int                             `json:"current_score"`
	Total        int64                           `json:"total"`
	Transactions []ReputationTransactionResponse `json:"transactions"`
}
