package domain

import "time"

type Order struct {
	OrderID       int        `json:"order_id" gorm:"primaryKey;autoIncrement;column:orderid"`
	ListingID     int        `json:"listing_id" gorm:"not null;column:listingid;index"`
	BuyerID       int        `json:"buyer_id" gorm:"not null;column:buyerid"`
	Quantity      int        `json:"quantity" gorm:"not null;default:1;column:quantity"`
	TotalPrice    float64    `json:"total_price" gorm:"type:numeric(18,2);not null;column:totalprice"`
	OrderStatus   string     `json:"order_status" gorm:"type:varchar(30);not null;default:'PENDING';column:orderstatus"`
	PaymentMethod string     `json:"payment_method" gorm:"type:varchar(30);not null;default:'COD';column:paymentmethod"`
	PaymentStatus string     `json:"payment_status" gorm:"type:varchar(20);not null;default:'UNPAID';column:paymentstatus"`
	UnitPrice     float64    `json:"unit_price" gorm:"type:numeric(18,2);not null;column:unitprice"`
	CreatedAt     time.Time  `json:"created_at" gorm:"not null;column:createdat;default:CURRENT_TIMESTAMP"`
	UpdatedAt     *time.Time `json:"updated_at" gorm:"column:updatedat"`
}

func (Order) TableName() string {
	return "marketplace_orders"
}
