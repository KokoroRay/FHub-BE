package domain

import (
	"time"
)

type FeedItem struct {
	ID        string    `json:"id" gorm:"primaryKey;type:varchar(64)"`
	UserID    string    `json:"user_id" gorm:"type:varchar(64);index"`
	PostID    string    `json:"post_id" gorm:"type:varchar(64);index"`
	Score     float64   `json:"score"`
	CreatedAt time.Time `json:"created_at"`
}
