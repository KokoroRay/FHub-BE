package domain

import (
	"errors"
	"time"
)

var (
	ErrBadgeNotFound   = errors.New("badge not found")
	ErrBadgeCodeExists = errors.New("badge code already exists")
	ErrBadgeNameExists = errors.New("badge name already exists")
	ErrBadgeInUse      = errors.New("badge is currently assigned to users and cannot be deleted")
	ErrInvalidInput    = errors.New("invalid request payload")
)

type Badge struct {
	BadgeID        int       `json:"badge_id" gorm:"primaryKey;autoIncrement;column:badgeid"`
	BadgeCode      string    `json:"badge_code" gorm:"type:varchar(50);not null;unique;column:badgecode"`
	BadgeName      string    `json:"badge_name" gorm:"type:varchar(100);not null;unique;column:badgename"`
	Description    string    `json:"description" gorm:"type:varchar(500);column:description"`
	IconURL        string    `json:"icon_url" gorm:"type:varchar(500);column:iconurl"`
	PointThreshold int       `json:"point_threshold" gorm:"not null;default:0;column:pointthreshold"`
	IsActive       bool      `json:"is_active" gorm:"not null;default:true;column:isactive"`
	CreatedAt      time.Time `json:"created_at" gorm:"not null;column:createdat;default:CURRENT_TIMESTAMP"`
}

func (Badge) TableName() string {
	return "interaction_badge"
}

type CreateBadgeRequest struct {
	BadgeCode      string `json:"badge_code"`
	BadgeName      string `json:"badge_name"`
	Description    string `json:"description"`
	IconURL        string `json:"icon_url"`
	PointThreshold int    `json:"point_threshold"`
	IsActive       *bool  `json:"is_active"`
}

type UpdateBadgeRequest struct {
	BadgeCode      string `json:"badge_code"`
	BadgeName      string `json:"badge_name"`
	Description    string `json:"description"`
	IconURL        string `json:"icon_url"`
	PointThreshold int    `json:"point_threshold"`
	IsActive       *bool  `json:"is_active"`
}

