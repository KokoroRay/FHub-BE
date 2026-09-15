package domain

import "errors"

// ErrAuditLogNotFound là lỗi sentinel (lỗi định danh chuẩn) được trả về
// khi không tìm thấy bản ghi AuditLog với ID đã cho trong Database.
//
// Việc sử dụng sentinel error thay vì so sánh chuỗi ("string comparison")
// cho phép tầng HTTP Handler kiểm tra lỗi một cách type-safe bằng errors.Is().
// Đây là best practice trong Go cho môi trường production.
var ErrAuditLogNotFound = errors.New("audit log not found")
