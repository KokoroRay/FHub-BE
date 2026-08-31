package domain

import (
	"time"
)

type FileMetadata struct {
	ID          string    `json:"id" gorm:"primaryKey;type:varchar(64)"`
	UploaderID  string    `json:"uploader_id" gorm:"type:varchar(64);index"`
	FileName    string    `json:"file_name" gorm:"type:varchar(255)"`
	FileSize    int64     `json:"file_size"`
	FileType    string    `json:"file_type" gorm:"type:varchar(64)"`
	S3Key       string    `json:"s3_key" gorm:"type:varchar(512)"`
	S3Bucket    string    `json:"s3_bucket" gorm:"type:varchar(128)"`
	CreatedAt   time.Time `json:"created_at"`
}
