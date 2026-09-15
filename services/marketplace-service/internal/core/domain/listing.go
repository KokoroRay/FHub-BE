package domain

import "time"

type Listing struct {
	ListingID   int        `json:"listing_id" gorm:"primaryKey;autoIncrement;column:listingid"`
	CategoryID  int        `json:"category_id" gorm:"not null;column:categoryid;index"`
	SellerID    int        `json:"seller_id" gorm:"not null;column:sellerid"`
	Title       string     `json:"title" gorm:"type:varchar(255);not null;column:title"`
	Description string     `json:"description" gorm:"type:text;not null;column:description"`
	Price       float64    `json:"price" gorm:"type:numeric(18,2);not null;default:0;column:price"`
	Quantity    int        `json:"quantity" gorm:"not null;default:1;column:quantity"`
	Status      string     `json:"status" gorm:"type:varchar(30);not null;default:'AVAILABLE';column:status"`
	Condition   string     `json:"condition" gorm:"type:varchar(20);column:condition"`
	CreatedAt   time.Time  `json:"created_at" gorm:"not null;column:createdat;default:CURRENT_TIMESTAMP"`
	UpdatedAt   *time.Time `json:"updated_at" gorm:"column:updatedat"`
	DeletedAt   *time.Time `json:"deleted_at" gorm:"column:deletedat"`
}

func (Listing) TableName() string {
	return "marketplace_listings"
}
