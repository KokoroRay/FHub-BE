package domain

import "time"

// EngagementTarget biểu diễn đối tượng nội dung bên ngoài được tương tác (vote, bookmark)
type EngagementTarget struct {
	EngagementTargetId int64     `json:"engagement_target_id" gorm:"primaryKey;autoIncrement;column:EngagementTargetId"`
	TargetType         string    `json:"target_type" gorm:"type:varchar(50);not null;uniqueIndex:uq_engagementtargets_targettype_externaltargetid,priority:1;column:TargetType"`
	ExternalTargetId   int64     `json:"external_target_id" gorm:"not null;uniqueIndex:uq_engagementtargets_targettype_externaltargetid,priority:2;column:ExternalTargetId"`
	OwnerUserId        *int64    `json:"owner_user_id,omitempty" gorm:"column:OwnerUserId"`
	OwnerStaffId       *int64    `json:"owner_staff_id,omitempty" gorm:"column:OwnerStaffId"`
	IsActive           bool      `json:"is_active" gorm:"not null;default:true;column:IsActive"`
	CreatedAt          time.Time `json:"created_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:CreatedAt"`
	UpdatedAt          time.Time `json:"updated_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:UpdatedAt"`
}
