package domain

import "time"

// CommunicationAccount đại diện cho tài khoản giao tiếp và cấu hình nhận tin nhắn, thông báo của người dùng/nhân viên
type CommunicationAccount struct {
	CommunicationAccountId    int64      `json:"communication_account_id" gorm:"primaryKey;autoIncrement;column:CommunicationAccountId"`
	UserId                    *int64     `json:"user_id,omitempty" gorm:"unique;column:UserId"`
	StaffId                   *int64     `json:"staff_id,omitempty" gorm:"unique;column:StaffId"`
	AllowDirectMessages       bool       `json:"allow_direct_messages" gorm:"not null;default:true;column:AllowDirectMessages"`
	EmailNotificationsEnabled bool       `json:"email_notifications_enabled" gorm:"not null;default:true;column:EmailNotificationsEnabled"`
	PushNotificationsEnabled  bool       `json:"push_notifications_enabled" gorm:"not null;default:true;column:PushNotificationsEnabled"`
	IsActive                  bool       `json:"is_active" gorm:"not null;default:true;column:IsActive"`
	LastSeenAt                *time.Time `json:"last_seen_at,omitempty" gorm:"type:timestamp;column:LastSeenAt"`
	CreatedAt                 time.Time  `json:"created_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:CreatedAt"`
	UpdatedAt                 time.Time  `json:"updated_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:UpdatedAt"`
}
