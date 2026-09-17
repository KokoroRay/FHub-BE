// Package repository triển khai các Output Port (AuditLogRepository)
// bằng cách sử dụng GORM để tương tác trực tiếp với cơ sở dữ liệu PostgreSQL.
package repository

import (
	"context"
	"errors"
	"math"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"gorm.io/gorm"
)

// auditLogRepository là struct nội bộ triển khai interface ports.AuditLogRepository.
// Nó đóng gói một instance *gorm.DB để thực hiện các thao tác với DB.
type auditLogRepository struct {
	db *gorm.DB
}

// NewAuditLogRepository khởi tạo và trả về một AuditLogRepository mới.
// Hàm này được gọi trong router.go khi thực hiện Dependency Injection.
func NewAuditLogRepository(db *gorm.DB) ports.AuditLogRepository {
	return &auditLogRepository{db: db}
}

// buildQuery là hàm helper nội bộ, xây dựng câu truy vấn GORM động dựa trên bộ lọc.
// Mỗi điều kiện chỉ được thêm vào nếu trường tương ứng trong filter không rỗng/không bằng 0.
func (r *auditLogRepository) buildQuery(filter ports.AuditLogFilter) *gorm.DB {
	query := r.db.Model(&domain.AuditLog{})

	// Lọc theo khoảng thời gian: từ startDate
	if filter.StartDate != "" {
		query = query.Where("timestamp >= ?", filter.StartDate)
	}
	// Lọc theo khoảng thời gian: đến endDate
	if filter.EndDate != "" {
		query = query.Where("timestamp <= ?", filter.EndDate)
	}
	// Lọc theo loại hành động (CREATE, UPDATE, DELETE, ...)
	if filter.ActionType != "" {
		query = query.Where("actiontype = ?", filter.ActionType)
	}
	// Lọc theo ID người thực hiện hành động
	if filter.ActorID > 0 {
		query = query.Where("actorid = ?", filter.ActorID)
	}
	// Lọc theo tên tài nguyên bị tác động (Campus, User, ...)
	if filter.ResourceName != "" {
		query = query.Where("resourcename = ?", filter.ResourceName)
	}
	// Lọc theo trạng thái hành động (Success, Failed)
	if filter.Status != "" {
		query = query.Where("status = ?", filter.Status)
	}

	return query
}

// FindLogs lấy danh sách Audit Log từ DB có hỗ trợ lọc và phân trang.
// Trả về tổng số bản ghi (total) để frontend tính số trang.
// Luôn sắp xếp theo thời gian mới nhất trước (timestamp DESC).
func (r *auditLogRepository) FindLogs(ctx context.Context, filter ports.AuditLogFilter) (ports.PaginatedAuditLogs, error) {
	var logs []domain.AuditLog
	var total int64

	query := r.buildQuery(filter).WithContext(ctx)

	// Đếm tổng số bản ghi khớp với bộ lọc (trước khi phân trang)
	if err := query.Count(&total).Error; err != nil {
		return ports.PaginatedAuditLogs{}, err
	}

	// Áp dụng giá trị mặc định cho phân trang nếu không được truyền vào
	if filter.Page <= 0 {
		filter.Page = 1
	}
	if filter.PageSize <= 0 {
		filter.PageSize = 10
	}

	// Tính offset: bỏ qua bao nhiêu bản ghi đầu tiên
	offset := (filter.Page - 1) * filter.PageSize

	// Thực hiện truy vấn có sắp xếp, offset và limit
	if err := query.Order("timestamp DESC").Offset(offset).Limit(filter.PageSize).Find(&logs).Error; err != nil {
		return ports.PaginatedAuditLogs{}, err
	}

	// Tính tổng số trang bằng cách làm tròn lên
	totalPages := int(math.Ceil(float64(total) / float64(filter.PageSize)))

	return ports.PaginatedAuditLogs{
		Logs:       logs,
		Total:      total,
		Page:       filter.Page,
		PageSize:   filter.PageSize,
		TotalPages: totalPages,
	}, nil
}

// FindLogByID lấy chi tiết một bản ghi AuditLog dựa vào khóa chính (ID).
// Trả về (nil, nil) nếu không tìm thấy record — đây là quy ước quan trọng
// để phân biệt "không tồn tại" với "lỗi DB thực sự".
func (r *auditLogRepository) FindLogByID(ctx context.Context, id uint) (*domain.AuditLog, error) {
	var log domain.AuditLog
	if err := r.db.WithContext(ctx).First(&log, id).Error; err != nil {
		// gorm.ErrRecordNotFound không phải là lỗi hệ thống — xử lý riêng
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, nil // Trả về nil, nil để Service tự ném ErrAuditLogNotFound
		}
		// Lỗi DB thực sự (timeout, mất kết nối...) — bubble up lên trên
		return nil, err
	}
	return &log, nil
}

// FindLogsForExport lấy toàn bộ Audit Log khớp với bộ lọc, KHÔNG phân trang.
// Được dùng riêng cho chức năng Export CSV — không nên dùng cho hiển thị UI
// vì có thể trả về số lượng lớn bản ghi.
func (r *auditLogRepository) FindLogsForExport(ctx context.Context, filter ports.AuditLogFilter) ([]domain.AuditLog, error) {
	var logs []domain.AuditLog
	query := r.buildQuery(filter).WithContext(ctx)

	// Không giới hạn số lượng, sắp xếp theo thời gian mới nhất
	if err := query.Order("timestamp DESC").Find(&logs).Error; err != nil {
		return nil, err
	}
	return logs, nil
}
