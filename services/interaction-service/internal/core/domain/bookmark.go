package domain

import "time"

type Bookmark struct {
	BookmarkID   int        `json:"bookmark_id" gorm:"primaryKey;autoIncrement;column:bookmarkid"`
	TargetItemID int        `json:"target_item_id" gorm:"not null;column:targetitemid;index"`
	UserID       int        `json:"user_id" gorm:"not null;column:userid;index"`
	Note         string     `json:"note" gorm:"type:varchar(255);column:note"`
	CreatedAt    time.Time  `json:"created_at" gorm:"not null;column:createdat;default:CURRENT_TIMESTAMP"`
	UpdatedAt    *time.Time `json:"updated_at" gorm:"column:updatedat"`
	RemovedAt    *time.Time `json:"removed_at" gorm:"column:removedat"`
}

func (Bookmark) TableName() string {
	return "interaction_bookmark"
}
