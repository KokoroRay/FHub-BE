package domain

import "time"

type FollowStatsResponse struct {
	UserId         int64 `json:"user_id"`
	FollowersCount int64 `json:"followers_count"`
	FollowingCount int64 `json:"following_count"`
	IsFollowing    bool  `json:"is_following"`
}

type FollowStatusResponse struct {
	TargetUserId int64 `json:"target_user_id"`
	IsFollowing  bool  `json:"is_following"`
}

type FollowUserItem struct {
	UserId     int64     `json:"user_id"`
	FollowedAt time.Time `json:"followed_at"`
}

type FollowListResponse struct {
	Items      []FollowUserItem `json:"items"`
	TotalCount int64            `json:"total_count"`
	Page       int              `json:"page"`
	PageSize   int              `json:"page_size"`
}
