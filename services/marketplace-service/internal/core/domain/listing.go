package domain

import (
	"time"
)

type Listing struct {
	ID        string    `json:"id" gorm:"primaryKey;type:varchar(64)"`
	SellerID  string    `json:"seller_id" gorm:"type:varchar(64);index"`
	Title     string    `json:"title" gorm:"type:varchar(255)"`
	Price     float64   `json:"price"`
	Status    string    `json:"status" gorm:"type:varchar(32);default:'active'"`
	CreatedAt time.Time `json:"created_at"`
}
