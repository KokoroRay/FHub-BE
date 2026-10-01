package domain

import "time"

// AddBookmarkRequest represents the payload for adding a new bookmark
type AddBookmarkRequest struct {
	TargetType       string `json:"target_type" binding:"required"`
	ExternalTargetId int64  `json:"external_target_id" binding:"required"`
	Note             string `json:"note"` // Optional
}

// BookmarkResponse represents the response model for a bookmark
type BookmarkResponse struct {
	BookmarkId          int64     `json:"bookmark_id"`
	EngagementTargetId  int64     `json:"engagement_target_id"`
	EngagementAccountId int64     `json:"engagement_account_id"`
	TargetType          string    `json:"target_type"`
	ExternalTargetId    int64     `json:"external_target_id"`
	Note                string    `json:"note"`
	CreatedAt           time.Time `json:"created_at"`
}
