package domain

import "time"

// Bookmark biểu diễn bản ghi lưu trữ nội dung của người dùng
type Bookmark struct {
	BookmarkId          int64              `json:"bookmark_id" gorm:"primaryKey;autoIncrement;column:BookmarkId"`
	EngagementTargetId  int64              `json:"engagement_target_id" gorm:"not null;uniqueIndex:uq_bookmarks_engagementaccountid_engagementtargetid,priority:2;column:EngagementTargetId"`
	EngagementAccountId int64              `json:"engagement_account_id" gorm:"not null;uniqueIndex:uq_bookmarks_engagementaccountid_engagementtargetid,priority:1;column:EngagementAccountId"`
	Note                *string            `json:"note,omitempty" gorm:"type:varchar(500);column:Note"`
	CreatedAt           time.Time          `json:"created_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:CreatedAt"`
	RemovedAt           *time.Time         `json:"removed_at,omitempty" gorm:"type:timestamp;column:RemovedAt"`
	EngagementTarget    *EngagementTarget  `json:"engagement_target,omitempty" gorm:"foreignKey:EngagementTargetId;references:EngagementTargetId;belongsTo"`
	EngagementAccount   *EngagementAccount `json:"engagement_account,omitempty" gorm:"foreignKey:EngagementAccountId;references:EngagementAccountId;belongsTo"`
}
