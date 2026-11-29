package domain

import "time"

// NotificationCampaign đại diện cho chiến dịch gửi thông báo hàng loạt theo đối tượng và kênh phân phối
type NotificationCampaign struct {
	NotificationCampaignId int64                 `json:"notification_campaign_id" gorm:"primaryKey;autoIncrement;column:NotificationCampaignId"`
	CreatedByAccountId     int64                 `json:"created_by_account_id" gorm:"not null;column:CreatedByAccountId"`
	CampaignType           string                `json:"campaign_type" gorm:"type:varchar(50);not null;column:CampaignType"`
	Title                  string                `json:"title" gorm:"type:varchar(300);not null;column:Title"`
	Body                   string                `json:"body" gorm:"type:text;not null;column:Body"`
	AudienceType           string                `json:"audience_type" gorm:"type:varchar(30);not null;default:'ALL';column:AudienceType"`
	TargetCampusId         *int64                `json:"target_campus_id,omitempty" gorm:"column:TargetCampusId"`
	TargetMajorId          *int64                `json:"target_major_id,omitempty" gorm:"column:TargetMajorId"`
	TargetSpecializationId *int64                `json:"target_specialization_id,omitempty" gorm:"column:TargetSpecializationId"`
	DeliveryChannels       string                `json:"delivery_channels" gorm:"type:varchar(100);not null;column:DeliveryChannels"`
	IsMandatory            bool                  `json:"is_mandatory" gorm:"not null;default:false;column:IsMandatory"`
	Status                 string                `json:"status" gorm:"type:varchar(30);not null;default:'DRAFT';column:Status"`
	ScheduledAt            *time.Time            `json:"scheduled_at,omitempty" gorm:"type:timestamp;column:ScheduledAt"`
	SentAt                 *time.Time            `json:"sent_at,omitempty" gorm:"type:timestamp;column:SentAt"`
	CreatedAt              time.Time             `json:"created_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:CreatedAt"`
	UpdatedAt              time.Time             `json:"updated_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:UpdatedAt"`
	CreatedByAccount       *CommunicationAccount `json:"created_by_account,omitempty" gorm:"foreignKey:CreatedByAccountId;references:CommunicationAccountId;belongsTo"`
}
