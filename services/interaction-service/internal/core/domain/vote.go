package domain

import "time"

type Vote struct {
	VoteID       int        `json:"vote_id" gorm:"primaryKey;autoIncrement;column:voteid"`
	TargetItemID int        `json:"target_item_id" gorm:"not null;column:targetitemid;index"`
	UserID       int        `json:"user_id" gorm:"not null;column:userid;index"`
	VoteValue    int16      `json:"vote_value" gorm:"type:smallint;not null;column:votevalue"`
	CreatedAt    time.Time  `json:"created_at" gorm:"not null;column:createdat;default:CURRENT_TIMESTAMP"`
	UpdatedAt    *time.Time `json:"updated_at" gorm:"column:updatedat"`
	RemovedAt    *time.Time `json:"removed_at" gorm:"column:removedat"`
}

func (Vote) TableName() string {
	return "interaction_vote"
}
