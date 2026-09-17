package domain

import "time"

type FeedItem struct {
	FeedItemID   int64     `json:"feed_item_id" gorm:"primaryKey;autoIncrement;column:feeditemid"`
	TimelineID   int       `json:"timeline_id" gorm:"not null;column:timelineid;index"`
	SourceItemID int       `json:"source_item_id" gorm:"not null;column:sourceitemid"`
	ItemType     string    `json:"item_type" gorm:"type:varchar(30);not null;column:itemtype"`
	ActorID      int       `json:"actor_id" gorm:"not null;column:actorid"`
	Score        float64   `json:"score" gorm:"type:double precision;not null;default:0;column:score"`
	IsRead       bool      `json:"is_read" gorm:"not null;default:false;column:isread"`
	PublishedAt  time.Time `json:"published_at" gorm:"not null;column:publishedat;default:CURRENT_TIMESTAMP"`
	CreatedAt    time.Time `json:"created_at" gorm:"not null;column:createdat;default:CURRENT_TIMESTAMP"`
}

func (FeedItem) TableName() string {
	return "feed_feeditem"
}
