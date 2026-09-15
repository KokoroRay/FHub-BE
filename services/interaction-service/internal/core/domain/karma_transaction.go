package domain

import "time"

type KarmaTransaction struct {
	KarmaTransactionID int       `json:"karma_transaction_id" gorm:"primaryKey;autoIncrement;column:karmatransactionid"`
	VoteID             *int      `json:"vote_id" gorm:"column:voteid;index"`
	ReceiverUserID     int       `json:"receiver_user_id" gorm:"not null;column:receiveruserid"`
	Points             int       `json:"points" gorm:"not null;column:points"`
	Reason             string    `json:"reason" gorm:"type:varchar(50);not null;column:reason"`
	CreatedAt          time.Time `json:"created_at" gorm:"not null;column:createdat;default:CURRENT_TIMESTAMP"`
}

func (KarmaTransaction) TableName() string {
	return "interaction_karmatransaction"
}
