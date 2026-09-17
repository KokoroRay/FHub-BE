// Package handlers chứa các HTTP Handler — tầng tiếp nhận Request từ client (Postman, Frontend...).
// Đây là "Input Adapter" trong kiến trúc Hexagonal:
// - Nhận HTTP Request, parse tham số, gọi vào UseCase (Input Port).
// - Nhận kết quả từ UseCase, format thành HTTP Response (JSON hoặc CSV).
// - Không chứa bất kỳ Business Logic nào.
package handlers

import (
	"encoding/json"
	"errors"
	"net/http"
	"strconv"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
)

// AuditLogHandler đóng gói UseCase và xử lý tất cả các HTTP Request
// liên quan đến chức năng Quản lý Nhật Ký Hệ Thống.
type AuditLogHandler struct {
	useCase ports.AuditLogUseCase
}

// NewAuditLogHandler khởi tạo AuditLogHandler với UseCase được inject vào.
// Được gọi trong router.go khi wire up dependencies.
func NewAuditLogHandler(useCase ports.AuditLogUseCase) *AuditLogHandler {
	return &AuditLogHandler{useCase: useCase}
}

// AdminOnly là HTTP Middleware kiểm tra quyền Admin trước khi cho phép truy cập API.
//
// Trong kiến trúc Microservice thực tế:
// - API Gateway sẽ xác thực JWT và inject header "X-User-Role" vào request.
// - Service này tin tưởng header đó và chỉ kiểm tra giá trị.
// - Nếu header không đúng = "Admin", trả về 403 Forbidden ngay lập tức.
func AdminOnly(next http.HandlerFunc) http.HandlerFunc {
	return func(w http.ResponseWriter, r *http.Request) {
		// Đọc role từ header được inject bởi API Gateway
		role := r.Header.Get("X-User-Role")
		if role != "Admin" {
			// Nếu không phải Admin, từ chối truy cập ngay lập tức
			writeJSONError(w, http.StatusForbidden, "Forbidden: Admin role required")
			return
		}
		// Nếu hợp lệ, cho phép đi tiếp vào handler thực sự
		next.ServeHTTP(w, r)
	}
}

// writeJSONError là hàm helper nội bộ, ghi một response lỗi chuẩn JSON.
// Tất cả API đều trả về cùng một cấu trúc lỗi để client dễ xử lý:
// { "status": <http_code>, "message": "<mô tả lỗi>" }
func writeJSONError(w http.ResponseWriter, statusCode int, message string) {
	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(statusCode)
	json.NewEncoder(w).Encode(map[string]interface{}{
		"status":  statusCode,
		"message": message,
	})
}

// GetAuditLogs xử lý: GET /api/v1/audit-logs
// Chức năng: UC1 - Xem danh sách Audit Log
//
// Query Params (tất cả đều optional):
//   - page         : Trang hiện tại (mặc định: 1)
//   - pageSize     : Số bản ghi mỗi trang (mặc định: 10)
//   - startDate    : Lọc từ ngày (ISO 8601)
//   - endDate      : Lọc đến ngày (ISO 8601)
//   - actionType   : Lọc theo loại hành động (CREATE/UPDATE/DELETE...)
//   - actorId      : Lọc theo ID người thực hiện
//   - resourceName : Lọc theo tên tài nguyên
//   - status       : Lọc theo trạng thái (Success/Failed)
//
// Response: 200 OK với body JSON chứa danh sách và thông tin phân trang
func (h *AuditLogHandler) GetAuditLogs(w http.ResponseWriter, r *http.Request) {
	q := r.URL.Query()

	// Parse các tham số phân trang từ query string
	page, _ := strconv.Atoi(q.Get("page"))
	pageSize, _ := strconv.Atoi(q.Get("pageSize"))
	// Parse actorId (nếu không có hoặc không hợp lệ, giá trị sẽ là 0 = không lọc)
	actorID, _ := strconv.Atoi(q.Get("actorId"))

	// Tạo struct bộ lọc từ các tham số nhận được
	filter := ports.AuditLogFilter{
		StartDate:    q.Get("startDate"),
		EndDate:      q.Get("endDate"),
		ActionType:   q.Get("actionType"),
		ActorID:      actorID,
		ResourceName: q.Get("resourceName"),
		Status:       q.Get("status"),
		Page:         page,
		PageSize:     pageSize,
	}

	// Gọi xuống UseCase để lấy dữ liệu
	result, err := h.useCase.GetAuditLogs(r.Context(), filter)
	if err != nil {
		// Lỗi không mong muốn (DB lỗi, timeout...) → 500 Internal Server Error
		writeJSONError(w, http.StatusInternalServerError, "An unexpected error occurred")
		return
	}

	// Trả về JSON 200 OK với dữ liệu phân trang
	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(http.StatusOK)
	json.NewEncoder(w).Encode(result)
}

// GetLogDetail xử lý: GET /api/v1/audit-logs/{id}
// Chức năng: UC2 - Xem chi tiết một Audit Log
//
// Path Params:
//   - id : ID của Audit Log cần xem (số nguyên dương)
//
// Response:
//   - 200 OK     : Tìm thấy, trả về chi tiết Audit Log dạng JSON
//   - 400 Bad Request : ID không phải số nguyên hợp lệ
//   - 404 Not Found  : Không tìm thấy Audit Log với ID đã cho
//   - 500 Internal Server Error: Lỗi DB hoặc hệ thống
func (h *AuditLogHandler) GetLogDetail(w http.ResponseWriter, r *http.Request) {
	// Dùng r.PathValue() — API của Go 1.22 để lấy path parameter {id} từ route
	idStr := r.PathValue("id")
	id, err := strconv.Atoi(idStr)
	// Validate: ID phải là số nguyên dương
	if err != nil || id <= 0 {
		writeJSONError(w, http.StatusBadRequest, "Invalid ID: must be a positive integer")
		return
	}

	// Gọi UseCase để lấy chi tiết log
	logDetail, err := h.useCase.GetLogDetail(r.Context(), uint(id))
	if err != nil {
		// Dùng errors.Is() để kiểm tra type-safe với sentinel error
		if errors.Is(err, domain.ErrAuditLogNotFound) {
			// Trả về 404 khi không tìm thấy
			writeJSONError(w, http.StatusNotFound, "Audit log not found")
			return
		}
		// Lỗi DB hoặc lỗi hệ thống khác → 500
		writeJSONError(w, http.StatusInternalServerError, "An unexpected error occurred")
		return
	}

	// Trả về JSON 200 OK với chi tiết log
	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(http.StatusOK)
	json.NewEncoder(w).Encode(logDetail)
}

// ExportLogs xử lý: GET /api/v1/audit-logs/export
// Chức năng: UC3 - Xuất danh sách Audit Log ra file CSV
//
// Query Params (optional): startDate, endDate, actionType, actorId, resourceName, status
// (Giống GetAuditLogs nhưng không có page/pageSize vì xuất toàn bộ)
//
// Response:
//   - 200 OK với Content-Type: text/csv và header Content-Disposition để trình duyệt tải xuống
//   - Tên file download: audit_logs.csv
func (h *AuditLogHandler) ExportLogs(w http.ResponseWriter, r *http.Request) {
	q := r.URL.Query()
	actorID, _ := strconv.Atoi(q.Get("actorId"))

	// Tạo bộ lọc (không có page/pageSize vì export sẽ lấy toàn bộ)
	filter := ports.AuditLogFilter{
		StartDate:    q.Get("startDate"),
		EndDate:      q.Get("endDate"),
		ActionType:   q.Get("actionType"),
		ActorID:      actorID,
		ResourceName: q.Get("resourceName"),
		Status:       q.Get("status"),
	}

	// Gọi UseCase để tạo nội dung CSV
	csvData, err := h.useCase.ExportLogs(r.Context(), filter)
	if err != nil {
		writeJSONError(w, http.StatusInternalServerError, "An unexpected error occurred")
		return
	}

	// Set header để trình duyệt nhận diện đây là file CSV cần tải xuống
	w.Header().Set("Content-Type", "text/csv")
	w.Header().Set("Content-Disposition", "attachment;filename=audit_logs.csv")
	w.WriteHeader(http.StatusOK)
	w.Write(csvData)
}

// ExportGlobalReport xử lý: GET /api/v1/reports/global/export
// Chức năng: UC4 - Xuất báo cáo tổng hợp dữ liệu toàn hệ thống ra file CSV
//
// Query Params:
//   - startDate : Từ ngày (ISO 8601) — optional
//   - endDate   : Đến ngày (ISO 8601) — optional
//
// Response:
//   - 200 OK với Content-Type: text/csv
//   - Tên file download: global_report.csv
//   - File chứa toàn bộ nhật ký hệ thống trong khoảng thời gian đã chọn
func (h *AuditLogHandler) ExportGlobalReport(w http.ResponseWriter, r *http.Request) {
	q := r.URL.Query()
	startDate := q.Get("startDate")
	endDate := q.Get("endDate")

	// Gọi UseCase để tạo nội dung báo cáo tổng hợp CSV
	csvData, err := h.useCase.ExportGlobalReport(r.Context(), startDate, endDate)
	if err != nil {
		writeJSONError(w, http.StatusInternalServerError, "An unexpected error occurred")
		return
	}

	// Trả về file CSV với tên global_report.csv
	w.Header().Set("Content-Type", "text/csv")
	w.Header().Set("Content-Disposition", "attachment;filename=global_report.csv")
	w.WriteHeader(http.StatusOK)
	w.Write(csvData)
}
