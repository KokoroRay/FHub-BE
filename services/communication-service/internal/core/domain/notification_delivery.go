package domain

import "time"

// NotificationDelivery theo dõi trạng thái và lịch sử phân phối của một thông báo qua từng kênh
type NotificationDelivery struct {
	NotificationDeliveryId int64         `json:"notification_delivery_id" gorm:"primaryKey;autoIncrement;column:NotificationDeliveryId"`
	NotificationId         int64         `json:"notification_id" gorm:"not null;column:NotificationId"`
	Channel                string        `json:"channel" gorm:"type:varchar(30);not null;column:Channel"`
	Destination            *string       `json:"destination,omitempty" gorm:"type:varchar(500);column:Destination"`
	DeliveryStatus         string        `json:"delivery_status" gorm:"type:varchar(30);not null;default:'PENDING';column:DeliveryStatus"`
	AttemptCount           int           `json:"attempt_count" gorm:"not null;default:0;column:AttemptCount"`
	ProviderMessageId      *string       `json:"provider_message_id,omitempty" gorm:"type:varchar(255);column:ProviderMessageId"`
	SentAt                 *time.Time    `json:"sent_at,omitempty" gorm:"type:timestamp;column:SentAt"`
	DeliveredAt            *time.Time    `json:"delivered_at,omitempty" gorm:"type:timestamp;column:DeliveredAt"`
	FailedAt               *time.Time    `json:"failed_at,omitempty" gorm:"type:timestamp;column:FailedAt"`
	FailureReason          *string       `json:"failure_reason,omitempty" gorm:"type:varchar(500);column:FailureReason"`
	CreatedAt              time.Time     `json:"created_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:CreatedAt"`
	Notification           *Notification `json:"notification,omitempty" gorm:"foreignKey:NotificationId;references:NotificationId;belongsTo"`
}
