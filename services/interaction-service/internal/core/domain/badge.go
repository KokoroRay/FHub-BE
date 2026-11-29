package domain

import "time"

// Badge biểu diễn định nghĩa huy hiệu thành tích trong hệ thống
type Badge struct {
	BadgeId          int64     `json:"badge_id" gorm:"primaryKey;autoIncrement;column:BadgeId"`
	BadgeCode        string    `json:"badge_code" gorm:"type:varchar(50);not null;unique;column:BadgeCode"`
	BadgeName        string    `json:"badge_name" gorm:"type:varchar(150);not null;column:BadgeName"`
	Description      *string   `json:"description,omitempty" gorm:"type:varchar(500);column:Description"`
	IconUrl          *string   `json:"icon_url,omitempty" gorm:"type:varchar(1000);column:IconUrl"`
	CriteriaType     string    `json:"criteria_type" gorm:"type:varchar(50);not null;column:CriteriaType"`
	CriteriaValue    int       `json:"criteria_value" gorm:"not null;column:CriteriaValue"`
	IsActive         bool      `json:"is_active" gorm:"not null;default:true;column:IsActive"`
	CreatedByStaffId *int64    `json:"created_by_staff_id,omitempty" gorm:"column:CreatedByStaffId"`
	UpdatedByStaffId *int64    `json:"updated_by_staff_id,omitempty" gorm:"column:UpdatedByStaffId"`
	CreatedAt        time.Time `json:"created_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:CreatedAt"`
	UpdatedAt        time.Time `json:"updated_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:UpdatedAt"`
}
