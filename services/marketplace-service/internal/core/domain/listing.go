package domain

import "time"

type Listing struct {
	ListingID   int        `json:"listing_id" gorm:"primaryKey;autoIncrement;column:listing_id"`
	UserID      int        `json:"user_id" gorm:"not null;column:user_id;index"`
	Title       string     `json:"title" gorm:"type:varchar(255);not null;column:title"`
	Description string     `json:"description" gorm:"type:text;column:description"`
	Price       float64    `json:"price" gorm:"type:decimal(18,2);not null;column:price"`
	Status      string     `json:"status" gorm:"type:varchar(30);not null;column:status"`
	CreatedAt   time.Time  `json:"created_at" gorm:"not null;column:created_at;default:CURRENT_TIMESTAMP"`
	UpdatedAt   *time.Time `json:"updated_at" gorm:"column:updated_at"`
}

func (Listing) TableName() string {
	return "Listings"
}
