package domain

import (
	"time"
)

type Post struct {
	ID        string    `json:"id" gorm:"primaryKey;type:varchar(64)"`
	AuthorID  string    `json:"author_id" gorm:"type:varchar(64);index"`
	Content   string    `json:"content" gorm:"type:text"`
	CreatedAt time.Time `json:"created_at"`
}
