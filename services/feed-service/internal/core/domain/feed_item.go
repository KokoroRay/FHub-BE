package domain

import "time"

type FeedItem struct {
	FeedItemID   int       `json:"feed_item_id" gorm:"primaryKey;autoIncrement;column:feed_item_id"`
	UserID       int       `json:"user_id" gorm:"not null;column:user_id;index"`
	ContentType  string    `json:"content_type" gorm:"type:varchar(50);not null;column:content_type"`
	ContentID    int       `json:"content_id" gorm:"not null;column:content_id;index"`
	RankScore    float64   `json:"rank_score" gorm:"type:decimal(10,4);not null;column:rank_score"`
	DisplayOrder int       `json:"display_order" gorm:"not null;column:display_order"`
	CreatedAt    time.Time `json:"created_at" gorm:"not null;column:created_at;default:CURRENT_TIMESTAMP"`
}

func (FeedItem) TableName() string {
	return "FeedItem"
}
