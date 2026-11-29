package domain

import "time"

// Notification đại diện cho một thông báo gửi đến tài khoản người nhận
type Notification struct {
	NotificationId         int64                 `json:"notification_id" gorm:"primaryKey;autoIncrement;column:NotificationId"`
	NotificationCampaignId *int64                `json:"notification_campaign_id,omitempty" gorm:"column:NotificationCampaignId"`
	RecipientAccountId     int64                 `json:"recipient_account_id" gorm:"not null;column:RecipientAccountId"`
	NotificationType       string                `json:"notification_type" gorm:"type:varchar(50);not null;column:NotificationType"`
	Title                  string                `json:"title" gorm:"type:varchar(300);not null;column:Title"`
	Body                   string                `json:"body" gorm:"type:text;not null;column:Body"`
	TargetType             *string               `json:"target_type,omitempty" gorm:"type:varchar(50);column:TargetType"`
	TargetId               *int64                `json:"target_id,omitempty" gorm:"column:TargetId"`
	IsMandatory            bool                  `json:"is_mandatory" gorm:"not null;default:false;column:IsMandatory"`
	IsRead                 bool                  `json:"is_read" gorm:"not null;default:false;column:IsRead"`
	ReadAt                 *time.Time            `json:"read_at,omitempty" gorm:"type:timestamp;column:ReadAt"`
	CreatedAt              time.Time             `json:"created_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:CreatedAt"`
	ExpiresAt              *time.Time            `json:"expires_at,omitempty" gorm:"type:timestamp;column:ExpiresAt"`
	NotificationCampaign   *NotificationCampaign `json:"notification_campaign,omitempty" gorm:"foreignKey:NotificationCampaignId;references:NotificationCampaignId;belongsTo"`
	RecipientAccount       *CommunicationAccount `json:"recipient_account,omitempty" gorm:"foreignKey:RecipientAccountId;references:CommunicationAccountId;belongsTo"`
}
