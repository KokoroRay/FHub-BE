package domain

import (
	"time"
)

type Conversation struct {
	ID        string    `json:"id" gorm:"primaryKey;type:varchar(64)"`
	Title     string    `json:"title" gorm:"type:varchar(255)"`
	Type      string    `json:"type" gorm:"type:varchar(32)"`
	CreatedAt time.Time `json:"created_at"`
}
