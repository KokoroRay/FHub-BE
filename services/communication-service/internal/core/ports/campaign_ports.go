package ports

import (
	"context"

	"github.com/fhub/communication-service/internal/core/domain"
)

// ─────────────────────────────────────────────────────────────────────────────
// Repository Port (outbound – DB adapter implements this)
// ─────────────────────────────────────────────────────────────────────────────

// ICampaignRepository định nghĩa giao thức với tầng DB cho Official Broadcasts.
type ICampaignRepository interface {
	// GetAccountByUserID tra cứu CommunicationAccount theo UserId (Student/User actor).
	GetAccountByUserID(ctx context.Context, userID int64) (*domain.CommunicationAccount, error)

	// GetAccountByStaffID tra cứu CommunicationAccount theo StaffId (School Representative).
	GetAccountByStaffID(ctx context.Context, staffID int64) (*domain.CommunicationAccount, error)

	// Create tạo mới một NotificationCampaign.
	Create(ctx context.Context, campaign *domain.NotificationCampaign) error

	// GetByID lấy một NotificationCampaign theo PK.
	GetByID(ctx context.Context, id int64) (*domain.NotificationCampaign, error)

	// Update lưu toàn bộ campaign (full save – GORM Save).
	Update(ctx context.Context, campaign *domain.NotificationCampaign) error

	// List trả về danh sách có phân trang theo BroadcastFilter.
	List(ctx context.Context, filter BroadcastFilter) ([]*domain.NotificationCampaign, int64, error)
}

// ─────────────────────────────────────────────────────────────────────────────
// Service Port (inbound – handler gọi vào đây)
// ─────────────────────────────────────────────────────────────────────────────

// ICampaignService định nghĩa các nghiệp vụ quản lý Official Broadcast
// dành cho School Representative.
type ICampaignService interface {
	// CreateOfficialBroadcast tạo thông báo chính thức với audience filter.
	CreateOfficialBroadcast(ctx context.Context, req CreateBroadcastReq, actorID int64, actorType string) (*domain.NotificationCampaign, error)

	// ListBroadcasts trả về danh sách broadcast của chính Rep (phân trang).
	ListBroadcasts(ctx context.Context, actorID int64, actorType string, filter BroadcastFilter) (*BroadcastListResult, error)

	// GetBroadcastDetail lấy chi tiết một broadcast (chỉ chủ sở hữu).
	GetBroadcastDetail(ctx context.Context, id int64, actorID int64, actorType string) (*domain.NotificationCampaign, error)

	// UpdateBroadcast cập nhật nội dung / metadata broadcast (partial update).
	UpdateBroadcast(ctx context.Context, id int64, actorID int64, actorType string, req UpdateBroadcastReq) (*domain.NotificationCampaign, error)

	// DeleteOfficialBroadcast xoá mềm broadcast (Status = DELETED).
	DeleteOfficialBroadcast(ctx context.Context, id int64, actorID int64, actorType string) error
}

// ─────────────────────────────────────────────────────────────────────────────
// Request / Response DTOs dùng chung giữa handler và service
// ─────────────────────────────────────────────────────────────────────────────

// CreateBroadcastReq payload tạo Official Broadcast mới.
type CreateBroadcastReq struct {
	Title                  string `json:"title"`
	Body                   string `json:"body"`
	AudienceType           string `json:"audienceType"`            // ALL | CAMPUS | MAJOR | SPECIALIZATION
	TargetCampusID         *int64 `json:"targetCampusId"`          // bắt buộc khi CAMPUS
	TargetMajorID          *int64 `json:"targetMajorId"`           // bắt buộc khi MAJOR
	TargetSpecializationID *int64 `json:"targetSpecializationId"`  // bắt buộc khi SPECIALIZATION
	DeliveryChannels       string `json:"deliveryChannels"`        // mặc định "IN_APP"
	IsMandatory            bool   `json:"isMandatory"`
}

// UpdateBroadcastReq payload cập nhật broadcast (partial – chỉ field có giá trị).
type UpdateBroadcastReq struct {
	Title                  string  `json:"title"`
	Body                   string  `json:"body"`
	AudienceType           string  `json:"audienceType"`
	TargetCampusID         *int64  `json:"targetCampusId"`
	TargetMajorID          *int64  `json:"targetMajorId"`
	TargetSpecializationID *int64  `json:"targetSpecializationId"`
	IsMandatory            *bool   `json:"isMandatory"`
	Status                 *string `json:"status"` // chỉ chấp nhận "DRAFT" hoặc "PUBLISHED"
}

// BroadcastFilter tham số lọc và phân trang khi liệt kê broadcasts.
type BroadcastFilter struct {
	OwnerAccountID int64  // bắt buộc – chỉ trả về broadcast của chính Rep
	Status         string // tuỳ chọn – lọc theo status; mặc định bỏ DELETED
	Search         string // tuỳ chọn – tìm kiếm ILIKE theo Title
	PageNumber     int    // bắt đầu từ 1
	PageSize       int    // 1–100; mặc định 20
}

// BroadcastListResult kết quả trả về danh sách phân trang.
type BroadcastListResult struct {
	Items      []*domain.NotificationCampaign `json:"items"`
	TotalCount int64                          `json:"total_count"`
	PageNumber int                            `json:"page_number"`
	PageSize   int                            `json:"page_size"`
}
