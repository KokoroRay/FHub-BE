package domain

import "time"

type FileObject struct {
	FileObjectID     int       `json:"file_object_id" gorm:"primaryKey;autoIncrement;column:fileobjectid"`
	BucketID         int       `json:"bucket_id" gorm:"not null;column:bucketid;index"`
	UploaderID       int       `json:"uploader_id" gorm:"not null;column:uploaderid"`
	StorageKey       string    `json:"storage_key" gorm:"type:varchar(500);not null;column:storagekey"`
	OriginalFileName string    `json:"original_file_name" gorm:"type:varchar(255);not null;column:originalfilename"`
	FileURL          string    `json:"file_url" gorm:"type:varchar(1000);not null;column:fileurl"`
	FileSize         int64     `json:"file_size" gorm:"not null;column:filesize"`
	ContentType      string    `json:"content_type" gorm:"type:varchar(100);not null;column:contenttype"`
	CreatedAt        time.Time `json:"created_at" gorm:"not null;column:createdat;default:CURRENT_TIMESTAMP"`
}

func (FileObject) TableName() string {
	return "storage_fileobjects"
}
