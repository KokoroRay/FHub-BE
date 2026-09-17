// Package ports định nghĩa các "cổng" (interfaces) cho tầng Domain/Application.
// Đây là trung tâm của kiến trúc Hexagonal: tầng Domain không biết gì về cơ sở dữ liệu
// hay HTTP — nó chỉ giao tiếp qua các interface được định nghĩa ở đây.
package ports

import (
	"context"

	"github.com/fhub/interaction-service/internal/core/domain"
)

// AuditLogFilter chứa các tiêu chí để lọc và phân trang danh sách Audit Log.
// Tất cả các trường đều là optional — nếu để trống thì không áp dụng bộ lọc đó.
type AuditLogFilter struct {
	// StartDate: Chỉ lấy log từ thời điểm này trở đi (ISO 8601, ví dụ: "2026-01-01T00:00:00Z")
	StartDate string

	// EndDate: Chỉ lấy log đến thời điểm này (ISO 8601, ví dụ: "2026-12-31T23:59:59Z")
	EndDate string

	// ActionType: Lọc theo loại hành động, ví dụ: "CREATE", "UPDATE", "DELETE"
	ActionType string

	// ActorID: Lọc theo ID người dùng thực hiện hành động (0 = không lọc)
	ActorID int

	// ResourceName: Lọc theo tên tài nguyên bị tác động, ví dụ: "Campus", "User"
	ResourceName string

	// Status: Lọc theo kết quả hành động: "Success" hoặc "Failed"
	Status string

	// Page: Trang hiện tại (bắt đầu từ 1). Mặc định là 1 nếu không truyền.
	Page int

	// PageSize: Số bản ghi mỗi trang. Mặc định là 10 nếu không truyền.
	PageSize int
}

// PaginatedAuditLogs là cấu trúc dữ liệu trả về cho API lấy danh sách log,
// bao gồm dữ liệu và thông tin phân trang.
type PaginatedAuditLogs struct {
	// Logs là danh sách các bản ghi audit log trên trang hiện tại
	Logs []domain.AuditLog `json:"logs"`

	// Total là tổng số bản ghi khớp với bộ lọc (không phân trang)
	Total int64 `json:"total"`

	// Page là trang hiện tại đang được trả về
	Page int `json:"page"`

	// PageSize là số bản ghi tối đa trên mỗi trang
	PageSize int `json:"pageSize"`

	// TotalPages là tổng số trang (tính từ Total và PageSize)
	TotalPages int `json:"totalPages"`
}

// AuditLogRepository là "Output Port" — interface định nghĩa các thao tác
// với cơ sở dữ liệu mà tầng Service cần.
// Tầng Infrastructure (adapters/repository) sẽ triển khai interface này.
type AuditLogRepository interface {
	// FindLogs lấy danh sách Audit Log có phân trang và lọc theo filter
	FindLogs(ctx context.Context, filter AuditLogFilter) (PaginatedAuditLogs, error)

	// FindLogByID lấy chi tiết một Audit Log theo ID.
	// Trả về (nil, nil) nếu không tìm thấy — không phải lỗi DB.
	FindLogByID(ctx context.Context, id uint) (*domain.AuditLog, error)

	// FindLogsForExport lấy toàn bộ Audit Log khớp filter (không phân trang) để xuất file
	FindLogsForExport(ctx context.Context, filter AuditLogFilter) ([]domain.AuditLog, error)
}

// AuditLogUseCase là "Input Port" — interface định nghĩa các ca sử dụng (use cases)
// của chức năng Quản lý Nhật Ký Hệ Thống.
// Tầng Handler (adapters/handlers) sẽ gọi vào interface này.
type AuditLogUseCase interface {
	// GetAuditLogs: UC1 - Xem danh sách Audit Log (có lọc, tìm kiếm và phân trang)
	GetAuditLogs(ctx context.Context, filter AuditLogFilter) (PaginatedAuditLogs, error)

	// GetLogDetail: UC2 - Xem chi tiết một Audit Log theo ID
	// Trả về domain.ErrAuditLogNotFound nếu không tồn tại
	GetLogDetail(ctx context.Context, id uint) (*domain.AuditLog, error)

	// ExportLogs: UC3 - Xuất danh sách Audit Log ra file CSV theo bộ lọc
	ExportLogs(ctx context.Context, filter AuditLogFilter) ([]byte, error)

	// ExportGlobalReport: UC4 - Xuất báo cáo tổng hợp toàn hệ thống ra file CSV theo khoảng thời gian
	ExportGlobalReport(ctx context.Context, startDate string, endDate string) ([]byte, error)
}
