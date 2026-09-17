package domain

import "time"

type ListingCategory struct {
	CategoryID   int       `json:"category_id" gorm:"primaryKey;autoIncrement;column:categoryid"`
	CategoryName string    `json:"category_name" gorm:"type:varchar(100);not null;uniqueIndex;column:categoryname"`
	Description  string    `json:"description" gorm:"type:varchar(255);column:description"`
	CreatedAt    time.Time `json:"created_at" gorm:"not null;column:createdat;default:CURRENT_TIMESTAMP"`
}

func (ListingCategory) TableName() string {
	return "marketplace_listingcategories"
}
