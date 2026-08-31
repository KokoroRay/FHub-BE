package domain

import (
	"time"
)

type Order struct {
	ID        string    `json:"id" gorm:"primaryKey;type:varchar(64)"`
	BuyerID   string    `json:"buyer_id" gorm:"type:varchar(64);index"`
	ListingID string    `json:"listing_id" gorm:"type:varchar(64);index"`
	Amount    float64   `json:"amount"`
	Status    string    `json:"status" gorm:"type:varchar(32);default:'pending'"`
	CreatedAt time.Time `json:"created_at"`
}
