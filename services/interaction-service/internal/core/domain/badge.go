package domain

import "time"

type Badge struct {
	BadgeID        int       `json:"badge_id" gorm:"primaryKey;autoIncrement;column:badgeid"`
	BadgeCode      string    `json:"badge_code" gorm:"type:varchar(50);not null;uniqueIndex;column:badgecode"`
	BadgeName      string    `json:"badge_name" gorm:"type:varchar(100);not null;uniqueIndex;column:badgename"`
	Description    string    `json:"description" gorm:"type:varchar(500);column:description"`
	IconURL        string    `json:"icon_url" gorm:"type:varchar(500);column:iconurl"`
	PointThreshold int       `json:"point_threshold" gorm:"not null;default:0;column:pointthreshold"`
	IsActive       bool      `json:"is_active" gorm:"not null;default:true;column:isactive"`
	CreatedAt      time.Time `json:"created_at" gorm:"not null;column:createdat;default:CURRENT_TIMESTAMP"`
}

func (Badge) TableName() string {
	return "interaction_badge"
}
