package domain

import "time"

type UserTimeline struct {
	TimelineID      int       `json:"timeline_id" gorm:"primaryKey;autoIncrement;column:timelineid"`
	UserID          int       `json:"user_id" gorm:"not null;uniqueIndex;column:userid"`
	LastRefreshedAt time.Time `json:"last_refreshed_at" gorm:"not null;column:lastrefreshedat;default:CURRENT_TIMESTAMP"`
	CreatedAt       time.Time `json:"created_at" gorm:"not null;column:createdat;default:CURRENT_TIMESTAMP"`
}

func (UserTimeline) TableName() string {
	return "feed_usertimelines"
}
