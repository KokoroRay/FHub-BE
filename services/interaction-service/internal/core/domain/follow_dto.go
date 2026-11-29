package domain

import "time"

// FollowStatsResponse là DTO trả về thống kê số lượng người theo dõi và đang theo dõi
type FollowStatsResponse struct {
	UserId         int64 `json:"user_id"`
	FollowersCount int64 `json:"followers_count"`
	FollowingCount int64 `json:"following_count"`
	IsFollowing    bool  `json:"is_following"`
}

// FollowStatusResponse là DTO trả về trạng thái theo dõi đối với một người dùng mục tiêu
type FollowStatusResponse struct {
	TargetUserId int64 `json:"target_user_id"`
	IsFollowing  bool  `json:"is_following"`
}

// FollowUserItem là DTO biểu diễn một người dùng trong danh sách theo dõi
type FollowUserItem struct {
	UserId     int64     `json:"user_id"`
	FollowedAt time.Time `json:"followed_at"`
}

// FollowListResponse là DTO trả về danh sách người theo dõi/đang theo dõi có phân trang
type FollowListResponse struct {
	Items      []FollowUserItem `json:"items"`
	TotalCount int64            `json:"total_count"`
	Page       int              `json:"page"`
	PageSize   int              `json:"page_size"`
}
