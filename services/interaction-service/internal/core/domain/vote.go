package domain

import "time"

type Vote struct {
	ID        string    `json:"id"`
	UserID    string    `json:"user_id"`
	TargetID  string    `json:"target_id"`
	Type      string    `json:"type"` // e.g., "upvote", "downvote"
	CreatedAt time.Time `json:"created_at"`
}
