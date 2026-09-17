package domain

import "time"

type Bucket struct {
	BucketID         int       `json:"bucket_id" gorm:"primaryKey;autoIncrement;column:bucketid"`
	BucketName       string    `json:"bucket_name" gorm:"type:varchar(100);not null;uniqueIndex;column:bucketname"`
	IsPublic         bool      `json:"is_public" gorm:"not null;default:false;column:ispublic"`
	MaxFileSizeBytes int64     `json:"max_file_size_bytes" gorm:"not null;default:10485760;column:maxfilesizebytes"`
	AllowedMimeTypes string    `json:"allowed_mime_types" gorm:"type:varchar(255);column:allowedmimetypes"`
	CreatedAt        time.Time `json:"created_at" gorm:"not null;column:createdat;default:CURRENT_TIMESTAMP"`
}

func (Bucket) TableName() string {
	return "storage_buckets"
}
