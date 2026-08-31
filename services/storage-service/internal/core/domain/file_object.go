package domain

import "time"

type FileObject struct {
	FileObjectID    int       `json:"file_object_id" gorm:"primaryKey;autoIncrement;column:file_object_id"`
	FileName        string    `json:"file_name" gorm:"type:varchar(255);not null;column:file_name"`
	ContentType     string    `json:"content_type" gorm:"type:varchar(100);not null;column:content_type"`
	FileSize        int64     `json:"file_size" gorm:"not null;column:file_size"`
	StorageProvider string    `json:"storage_provider" gorm:"type:varchar(50);not null;column:storage_provider"`
	StoragePath     string    `json:"storage_path" gorm:"type:varchar(500);not null;column:storage_path"`
	CreatedAt       time.Time `json:"created_at" gorm:"not null;column:created_at;default:CURRENT_TIMESTAMP"`
}

func (FileObject) TableName() string {
	return "FileObjects"
}
