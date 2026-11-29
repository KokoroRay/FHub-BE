package domain

import "time"

// UserBlock lưu quan hệ chặn giao tiếp giữa hai tài khoản người dùng
type UserBlock struct {
	UserBlockId      int64                 `json:"user_block_id" gorm:"primaryKey;autoIncrement;column:UserBlockId"`
	BlockerAccountId int64                 `json:"blocker_account_id" gorm:"not null;uniqueIndex:uq_userblocks_blocker_blocked,priority:1;column:BlockerAccountId"`
	BlockedAccountId int64                 `json:"blocked_account_id" gorm:"not null;uniqueIndex:uq_userblocks_blocker_blocked,priority:2;column:BlockedAccountId"`
	Reason           *string               `json:"reason,omitempty" gorm:"type:varchar(500);column:Reason"`
	CreatedAt        time.Time             `json:"created_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:CreatedAt"`
	UnblockedAt      *time.Time            `json:"unblocked_at,omitempty" gorm:"type:timestamp;column:UnblockedAt"`
	BlockerAccount   *CommunicationAccount `json:"blocker_account,omitempty" gorm:"foreignKey:BlockerAccountId;references:CommunicationAccountId;belongsTo"`
	BlockedAccount   *CommunicationAccount `json:"blocked_account,omitempty" gorm:"foreignKey:BlockedAccountId;references:CommunicationAccountId;belongsTo"`
}
