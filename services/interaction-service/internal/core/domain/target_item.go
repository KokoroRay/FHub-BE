package domain

import "time"

type TargetItem struct {
	TargetItemID int       `json:"target_item_id" gorm:"primaryKey;autoIncrement;column:targetitemid"`
	OriginalID   int       `json:"original_id" gorm:"not null;column:originalid"`
	ItemType     string    `json:"item_type" gorm:"type:varchar(30);not null;column:itemtype"`
	OwnerUserID  int       `json:"owner_user_id" gorm:"not null;column:owneruserid"`
	CreatedAt    time.Time `json:"created_at" gorm:"not null;column:createdat;default:CURRENT_TIMESTAMP"`
}

func (TargetItem) TableName() string {
	return "interaction_targetitems"
}
