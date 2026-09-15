package domain

import (
	"time"
)

// AuditLog đại diện cho một bản ghi nhật ký hoạt động của hệ thống.
// Mỗi bản ghi lưu lại thông tin về: ai đã thực hiện, làm gì, trên tài nguyên nào,
// vào lúc nào và kết quả ra sao.
// Bảng trong PostgreSQL: interaction_service.auditlogs
type AuditLog struct {
	// ID là khóa chính, tự động tăng
	ID uint `gorm:"primaryKey;autoIncrement;column:auditlogid" json:"id"`

	// ActorID là ID của người dùng đã thực hiện hành động này
	ActorID int `gorm:"not null;column:actorid" json:"actorId"`

	// ActionType mô tả loại hành động, ví dụ: "CREATE", "UPDATE", "DELETE", "LOGIN", "EXPORT"
	ActionType string `gorm:"type:varchar(100);not null;column:actiontype" json:"actionType"`

	// ResourceName là tên tài nguyên bị tác động, ví dụ: "Campus", "User", "Major"
	ResourceName string `gorm:"type:varchar(100);not null;column:resourcename" json:"resourceName"`

	// TargetID là ID của tài nguyên cụ thể bị tác động (dạng chuỗi để linh hoạt với nhiều kiểu ID)
	TargetID string `gorm:"type:varchar(50);column:targetid" json:"targetId"`

	// Timestamp là thời điểm hành động được thực hiện, mặc định là thời điểm hiện tại
	Timestamp time.Time `gorm:"not null;default:CURRENT_TIMESTAMP;column:timestamp" json:"timestamp"`

	// Status là kết quả của hành động: "Success" hoặc "Failed"
	Status string `gorm:"type:varchar(30);not null;default:'Success';column:status" json:"status"`

	// Details chứa thông tin bổ sung tuỳ ý, ví dụ: payload request, thông báo lỗi...
	Details string `gorm:"type:text;column:details" json:"details,omitempty"`
}

// TableName ghi đè tên bảng mặc định của GORM để trỏ đúng vào
// bảng 'auditlogs' trong schema 'interaction_service' của PostgreSQL.
func (AuditLog) TableName() string {
	return "auditlogs"
}
