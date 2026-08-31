package domain

import "time"

type KarmaTransaction struct {
	KarmaTransactionID int       `json:"karma_transaction_id" gorm:"primaryKey;autoIncrement;column:karma_transaction_id"`
	VoteID             int       `json:"vote_id" gorm:"not null;column:vote_id;index"`
	UserID             int       `json:"user_id" gorm:"not null;column:user_id;index"`
	Amount             int       `json:"amount" gorm:"not null;column:amount"`
	CreatedAt          time.Time `json:"created_at" gorm:"not null;column:created_at;default:CURRENT_TIMESTAMP"`
}

func (KarmaTransaction) TableName() string {
	return "KarmaTransaction"
}
