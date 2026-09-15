// Package services chứa các Service — tầng xử lý nghiệp vụ cốt lõi (Business Logic).
// Đây là tầng trung tâm nhất trong Hexagonal Architecture:
// - Gọi xuống Repository (Output Port) để đọc dữ liệu từ DB.
// - Được gọi lên bởi Handler (Input Port) từ tầng HTTP.
// - Không phụ thuộc vào bất kỳ framework web hay thư viện DB nào.
package services

import (
	"bytes"
	"context"
	"encoding/csv"
	"fmt"
	"strconv"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
)

// auditLogService là struct nội bộ triển khai interface ports.AuditLogUseCase.
// Nó nhận một AuditLogRepository qua constructor để thực hiện các thao tác DB.
type auditLogService struct {
	repo ports.AuditLogRepository
}

// NewAuditLogService khởi tạo và trả về một AuditLogUseCase mới.
// Sử dụng Dependency Injection — nhận interface Repository, không phụ thuộc vào implementation cụ thể.
func NewAuditLogService(repo ports.AuditLogRepository) ports.AuditLogUseCase {
	return &auditLogService{repo: repo}
}

// GetAuditLogs triển khai UC1: Xem danh sách Audit Log.
// Chuyển tiếp bộ lọc xuống Repository và trả về kết quả phân trang.
func (s *auditLogService) GetAuditLogs(ctx context.Context, filter ports.AuditLogFilter) (ports.PaginatedAuditLogs, error) {
	// Ủy quyền hoàn toàn cho Repository để thực hiện truy vấn có lọc và phân trang
	return s.repo.FindLogs(ctx, filter)
}

// GetLogDetail triển khai UC2: Xem chi tiết một bản ghi Audit Log theo ID.
// Xử lý trường hợp "không tìm thấy" bằng cách chuyển đổi (nil, nil) từ Repository
// thành lỗi sentinel domain.ErrAuditLogNotFound để tầng Handler xử lý đúng HTTP 404.
func (s *auditLogService) GetLogDetail(ctx context.Context, id uint) (*domain.AuditLog, error) {
	// 1. Truy vấn DB thông qua Repository
	log, err := s.repo.FindLogByID(ctx, id)
	if err != nil {
		// Lỗi hệ thống (timeout, mất kết nối DB...) — đẩy lên Handler để xử lý HTTP 500
		return nil, err
	}
	// 2. Repository trả về nil khi không tìm thấy record
	if log == nil {
		// Chuyển đổi thành sentinel error — Handler sẽ dùng errors.Is() để nhận biết và trả 404
		return nil, domain.ErrAuditLogNotFound
	}
	// 3. Tìm thấy — trả về record cho Handler
	return log, nil
}

// ExportLogs triển khai UC3: Xuất danh sách Audit Log ra file CSV.
// Lấy toàn bộ bản ghi khớp với bộ lọc (không phân trang) rồi tạo nội dung CSV.
func (s *auditLogService) ExportLogs(ctx context.Context, filter ports.AuditLogFilter) ([]byte, error) {
	// 1. Lấy toàn bộ dữ liệu cần export (không dùng phân trang)
	logs, err := s.repo.FindLogsForExport(ctx, filter)
	if err != nil {
		return nil, err
	}

	// 2. Tạo file CSV từ danh sách log và trả về dưới dạng bytes
	return generateCSV(logs)
}

// ExportGlobalReport triển khai UC4: Xuất báo cáo tổng hợp toàn hệ thống ra file CSV.
// Lấy toàn bộ Audit Log trong khoảng thời gian được chỉ định, không lọc theo loại hành động.
// Kết quả file CSV dùng cho mục đích báo cáo hành chính, kiểm toán, hay phân tích bên ngoài.
func (s *auditLogService) ExportGlobalReport(ctx context.Context, startDate string, endDate string) ([]byte, error) {
	// Tạo bộ lọc chỉ theo khoảng thời gian, không lọc theo loại hành động hay tài nguyên
	filter := ports.AuditLogFilter{
		StartDate: startDate,
		EndDate:   endDate,
	}

	// 1. Lấy toàn bộ log trong khoảng thời gian từ Repository
	logs, err := s.repo.FindLogsForExport(ctx, filter)
	if err != nil {
		return nil, err
	}

	// 2. Tạo file CSV tổng hợp và trả về bytes
	return generateCSV(logs)
}

// generateCSV là hàm helper nội bộ dùng chung cho cả ExportLogs và ExportGlobalReport.
// Nhận vào danh sách AuditLog, ghi header và từng dòng dữ liệu vào buffer CSV,
// sau đó trả về toàn bộ nội dung dưới dạng []byte để Handler trả về cho client.
func generateCSV(logs []domain.AuditLog) ([]byte, error) {
	var buf bytes.Buffer
	writer := csv.NewWriter(&buf)

	// Ghi dòng tiêu đề (header) của file CSV
	if err := writer.Write([]string{"LogID", "ActorID", "ActionType", "ResourceName", "TargetID", "Timestamp", "Status", "Details"}); err != nil {
		return nil, err
	}

	// Ghi từng bản ghi AuditLog thành một dòng trong file CSV
	for _, log := range logs {
		row := []string{
			fmt.Sprintf("%d", log.ID),           // LogID
			strconv.Itoa(log.ActorID),            // ActorID
			log.ActionType,                       // ActionType
			log.ResourceName,                     // ResourceName
			log.TargetID,                         // TargetID
			log.Timestamp.Format(time.RFC3339),   // Timestamp (chuẩn ISO 8601)
			log.Status,                           // Status
			log.Details,                          // Details
		}
		if err := writer.Write(row); err != nil {
			return nil, err
		}
	}

	// Đẩy toàn bộ dữ liệu từ buffer CSV ra
	writer.Flush()

	// Kiểm tra lỗi cuối cùng sau khi Flush
	if err := writer.Error(); err != nil {
		return nil, err
	}

	return buf.Bytes(), nil
}
