package ports

import (
	"context"
	"time"

	"github.com/fhub/communication-service/internal/core/domain"
)

// ─────────────────────────────────────────────────────────────────────────────
// Cổng Repository (outbound – adapter cơ sở dữ liệu triển khai)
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

	// List trả về danh sách có phân trang theo BroadcastFilter (dành cho School Representative).
	List(ctx context.Context, filter BroadcastFilter) ([]*domain.NotificationCampaign, int64, error)

	// ListForStudent trả về danh sách broadcast khớp đối tượng sinh viên (Glocal Routing - BR-40).
	ListForStudent(ctx context.Context, filter StudentBroadcastFilter) ([]*StudentBroadcastItemDto, int64, int64, error)

	// GetDetailForStudent lấy chi tiết broadcast và kiểm tra sinh viên có thuộc audience không (IDOR Guard).
	GetDetailForStudent(ctx context.Context, id int64, accountID int64, campusID, majorID, specID *int64) (*StudentBroadcastDetailDto, error)

	// MarkAsReadForStudent đánh dấu sinh viên đã đọc broadcast.
	MarkAsReadForStudent(ctx context.Context, campaignID int64, accountID int64) error
}

// ─────────────────────────────────────────────────────────────────────────────
// Service Port (inbound – handler gọi vào đây)
// ─────────────────────────────────────────────────────────────────────────────

// ICampaignService định nghĩa các nghiệp vụ quản lý Official Broadcast
// dành cho School Representative và Student.
type ICampaignService interface {
	// CreateOfficialBroadcast tạo thông báo chính thức với audience filter (School Rep).
	CreateOfficialBroadcast(ctx context.Context, req CreateBroadcastReq, actorID int64, actorType string) (*domain.NotificationCampaign, error)

	// ListBroadcasts trả về danh sách broadcast của chính Rep (phân trang).
	ListBroadcasts(ctx context.Context, actorID int64, actorType string, filter BroadcastFilter) (*BroadcastListResult, error)

	// GetBroadcastDetail lấy chi tiết một broadcast (chỉ chủ sở hữu).
	GetBroadcastDetail(ctx context.Context, id int64, actorID int64, actorType string) (*domain.NotificationCampaign, error)

	// UpdateBroadcast cập nhật nội dung / metadata broadcast (partial update).
	UpdateBroadcast(ctx context.Context, id int64, actorID int64, actorType string, req UpdateBroadcastReq) (*domain.NotificationCampaign, error)

	// DeleteOfficialBroadcast xoá mềm broadcast (Status = DELETED).
	DeleteOfficialBroadcast(ctx context.Context, id int64, actorID int64, actorType string) error

	// ListBroadcastsForStudent trả về danh sách broadcast dành cho sinh viên kèm trạng thái đọc (UC19.2 / WBS 11.10).
	ListBroadcastsForStudent(ctx context.Context, userID int64, filter StudentBroadcastFilter) (*StudentBroadcastListResult, error)

	// GetBroadcastDetailForStudent lấy chi tiết broadcast cho sinh viên và tự động đánh dấu đã đọc (UC19.1 / WBS 11.11).
	GetBroadcastDetailForStudent(ctx context.Context, id int64, userID int64, campusID, majorID, specID *int64) (*StudentBroadcastDetailDto, error)

	// MarkBroadcastAsReadForStudent đánh dấu thủ công sinh viên đã đọc broadcast.
	MarkBroadcastAsReadForStudent(ctx context.Context, id int64, userID int64) error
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

// BroadcastFilter tham số lọc và phân trang khi liệt kê broadcasts (School Representative).
type BroadcastFilter struct {
	OwnerAccountID int64  // bắt buộc – chỉ trả về broadcast của chính Rep
	Status         string // tuỳ chọn – lọc theo status; mặc định bỏ DELETED
	Search         string // tuỳ chọn – tìm kiếm ILIKE theo Title
	PageNumber     int    // bắt đầu từ 1
	PageSize       int    // 1–100; mặc định 20
}

// BroadcastListResult kết quả trả về danh sách phân trang (School Representative).
type BroadcastListResult struct {
	Items      []*domain.NotificationCampaign `json:"items"`
	TotalCount int64                          `json:"total_count"`
	PageNumber int                            `json:"page_number"`
	PageSize   int                            `json:"page_size"`
}

// StudentBroadcastFilter tham số lọc và phân trang cho sinh viên xem broadcast (UC19.2 / WBS 11.10).
type StudentBroadcastFilter struct {
	AccountID        int64  // AccountId của sinh viên (dùng để join trạng thái IsRead)
	CampusID         *int64 // CampusId của sinh viên
	MajorID          *int64 // MajorId của sinh viên
	SpecializationID *int64 // SpecializationId của sinh viên
	Search           string // Tìm kiếm ILIKE theo Title hoặc Body
	IsMandatory      *bool  // Lọc thông báo bắt buộc / khẩn cấp
	IsRead           *bool  // Lọc theo trạng thái đã đọc / chưa đọc
	PageNumber       int    // Bắt đầu từ 1
	PageSize         int    // 1-100; mặc định 20
}

// StudentBroadcastItemDto thông tin tóm tắt broadcast hiển thị cho sinh viên trong danh sách.
type StudentBroadcastItemDto struct {
	NotificationCampaignId int64      `json:"notification_campaign_id"`
	Title                  string     `json:"title"`
	Body                   string     `json:"body"`
	AudienceType           string     `json:"audience_type"`
	TargetCampusId         *int64     `json:"target_campus_id,omitempty"`
	TargetMajorId          *int64     `json:"target_major_id,omitempty"`
	TargetSpecializationId *int64     `json:"target_specialization_id,omitempty"`
	DeliveryChannels       string     `json:"delivery_channels"`
	IsMandatory            bool       `json:"is_mandatory"`
	Status                 string     `json:"status"`
	SentAt                 *time.Time `json:"sent_at,omitempty"`
	CreatedAt              time.Time  `json:"created_at"`
	IsRead                 bool       `json:"is_read"`
	ReadAt                 *time.Time `json:"read_at,omitempty"`
}

// StudentBroadcastDetailDto chi tiết thông báo phát sóng kèm thông tin người gửi (UC19.1 / WBS 11.11).
type StudentBroadcastDetailDto struct {
	NotificationCampaignId int64      `json:"notification_campaign_id"`
	CreatedByAccountId     int64      `json:"created_by_account_id"`
	PublisherName          string     `json:"publisher_name,omitempty"`
	Title                  string     `json:"title"`
	Body                   string     `json:"body"`
	AudienceType           string     `json:"audience_type"`
	TargetCampusId         *int64     `json:"target_campus_id,omitempty"`
	TargetMajorId          *int64     `json:"target_major_id,omitempty"`
	TargetSpecializationId *int64     `json:"target_specialization_id,omitempty"`
	DeliveryChannels       string     `json:"delivery_channels"`
	IsMandatory            bool       `json:"is_mandatory"`
	Status                 string     `json:"status"`
	SentAt                 *time.Time `json:"sent_at,omitempty"`
	CreatedAt              time.Time  `json:"created_at"`
	IsRead                 bool       `json:"is_read"`
	ReadAt                 *time.Time `json:"read_at,omitempty"`
}

// StudentBroadcastListResult kết quả phân trang danh sách broadcast cho sinh viên.
type StudentBroadcastListResult struct {
	Items       []*StudentBroadcastItemDto `json:"items"`
	TotalCount  int64                      `json:"total_count"`
	PageNumber  int                        `json:"page_number"`
	PageSize    int                        `json:"page_size"`
	UnreadCount int64                      `json:"unread_count"`
}
