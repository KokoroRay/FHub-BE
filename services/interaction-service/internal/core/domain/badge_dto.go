package domain

import "time"

// BadgeResponse là DTO trả về thông tin chi tiết của một Badge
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

// BadgeListParams chứa các tham số lọc, phân trang và sắp xếp khi liệt kê Badge
type BadgeListParams struct {
	// Bộ lọc
	IsActive     *bool  // nil = tất cả, true = đang hoạt động, false = ngừng hoạt động
	CriteriaType string // khớp chính xác theo loại tiêu chí, rỗng = không lọc
	Keyword      string // tìm kiếm ILIKE theo BadgeCode hoặc BadgeName, rỗng = không lọc
	// Phân trang
	Page     int // bắt đầu từ 1, mặc định 1
	PageSize int // mặc định 20, tối đa 100
	// Sắp xếp
	SortBy  string // badge_id | badge_code | badge_name | criteria_type | criteria_value | created_at | updated_at
	SortDir string // "asc" | "desc", mặc định "asc"
}

// PagedBadgesResult là DTO trả về danh sách Badge có phân trang
type PagedBadgesResult struct {
	Data     []BadgeResponse `json:"data"`
	Total    int64           `json:"total"`
	Page     int             `json:"page"`
	PageSize int             `json:"page_size"`
}

// UserBadgeResponse là DTO biểu diễn một Badge đã được trao cho người dùng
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

// CreateBadgeRequest là DTO yêu cầu tạo mới một Badge từ quản trị viên
type CreateBadgeRequest struct {
	BadgeCode        string  `json:"badge_code"`
	BadgeName        string  `json:"badge_name"`
	Description      *string `json:"description,omitempty"`
	IconUrl          *string `json:"icon_url,omitempty"`
	CriteriaType     string  `json:"criteria_type"` // ví dụ: "KARMA_THRESHOLD", "MANUAL_AWARD", "UPVOTES_RECEIVED"
	CriteriaValue    int     `json:"criteria_value"`
	IsActive         *bool   `json:"is_active,omitempty"`
	CreatedByStaffId *int64  `json:"created_by_staff_id,omitempty"`
}

// UpdateBadgeRequest là DTO yêu cầu cập nhật thông tin Badge từ quản trị viên
type UpdateBadgeRequest struct {
	BadgeName        string  `json:"badge_name"`
	Description      *string `json:"description,omitempty"`
	IconUrl          *string `json:"icon_url,omitempty"`
	CriteriaType     string  `json:"criteria_type"`
	CriteriaValue    int     `json:"criteria_value"`
	IsActive         *bool   `json:"is_active,omitempty"`
	UpdatedByStaffId *int64  `json:"updated_by_staff_id,omitempty"`
}

// AwardBadgeRequest là DTO yêu cầu trao Badge thủ công cho người dùng
type AwardBadgeRequest struct {
	UserId      int64   `json:"user_id"`
	BadgeCode   string  `json:"badge_code"`
	AwardReason *string `json:"award_reason,omitempty"`
}

// RevokeBadgeRequest là DTO yêu cầu thu hồi Badge thủ công từ người dùng
type RevokeBadgeRequest struct {
	UserBadgeId int64   `json:"user_badge_id"`
	Reason      *string `json:"reason,omitempty"`
}

// BadgeEvaluationResult là DTO tóm tắt kết quả sau khi đánh giá điều kiện nhận Badge
type BadgeEvaluationResult struct {
	UserId           int64               `json:"user_id"`
	CurrentKarma     int                 `json:"current_karma"`
	EvaluatedBadges  int                 `json:"evaluated_badges"`
	NewBadgesAwarded []UserBadgeResponse `json:"new_badges_awarded"`
}
