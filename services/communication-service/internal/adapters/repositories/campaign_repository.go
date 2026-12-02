package repositories

import (
	"context"
	"errors"
	"strings"
	"time"

	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"gorm.io/gorm"
)

/*
LUỒNG DỮ LIỆU CAMPAIGN REPOSITORY (TỪ TRÊN XUỐNG DƯỚI):
1. Nhận yêu cầu truy vấn/lưu trữ từ `campaignService` (`campaign_service.go`).
2. Thao tác trực tiếp với PostgreSQL (schema `"Communication"`) qua GORM trên bảng `NotificationCampaigns` & `CommunicationAccounts`.
3. Trả entity `NotificationCampaign` / danh sách phân trang / `CommunicationAccount` ngược về `campaignService`.
*/

// campaignRepository triển khai thao tác cơ sở dữ liệu cho chiến dịch thông báo qua GORM.
type campaignRepository struct {
	db *gorm.DB
}

// NewCampaignRepository khởi tạo repository với dependency injection.
func NewCampaignRepository(db *gorm.DB) ports.ICampaignRepository {
	return &campaignRepository{db: db}
}

// GetAccountByUserID tra cứu CommunicationAccount theo UserId (Student/User actor).
func (r *campaignRepository) GetAccountByUserID(ctx context.Context, userID int64) (*domain.CommunicationAccount, error) {
	var account domain.CommunicationAccount
	err := r.db.WithContext(ctx).
		Where("\"UserId\" = ?", userID).
		Where("\"IsActive\" = ?", true).
		First(&account).Error
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, gorm.ErrRecordNotFound
		}
		return nil, err
	}
	return &account, nil
}

// GetAccountByStaffID tra cứu CommunicationAccount theo StaffId (School Representative).
func (r *campaignRepository) GetAccountByStaffID(ctx context.Context, staffID int64) (*domain.CommunicationAccount, error) {
	var account domain.CommunicationAccount
	err := r.db.WithContext(ctx).
		Where("\"StaffId\" = ?", staffID).
		Where("\"IsActive\" = ?", true).
		First(&account).Error
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, gorm.ErrRecordNotFound
		}
		return nil, err
	}
	return &account, nil
}

// Create tạo mới một NotificationCampaign.
func (r *campaignRepository) Create(ctx context.Context, campaign *domain.NotificationCampaign) error {
	return r.db.WithContext(ctx).Create(campaign).Error
}

// GetByID lấy campaign theo PK.
func (r *campaignRepository) GetByID(ctx context.Context, id int64) (*domain.NotificationCampaign, error) {
	var campaign domain.NotificationCampaign
	if err := r.db.WithContext(ctx).First(&campaign, id).Error; err != nil {
		return nil, err
	}
	return &campaign, nil
}

// Update lưu toàn bộ campaign (full save).
func (r *campaignRepository) Update(ctx context.Context, campaign *domain.NotificationCampaign) error {
	return r.db.WithContext(ctx).Save(campaign).Error
}

// List trả về danh sách broadcasts với filter và phân trang dành cho School Representative.
// Mặc định bỏ qua DELETED trừ khi filter.Status được chỉ định tường minh.
func (r *campaignRepository) List(ctx context.Context, filter ports.BroadcastFilter) ([]*domain.NotificationCampaign, int64, error) {
	// Chuẩn hoá phân trang tại tầng repository (phòng thủ kép)
	if filter.PageNumber < 1 {
		filter.PageNumber = 1
	}
	if filter.PageSize < 1 || filter.PageSize > 100 {
		filter.PageSize = 20
	}
	offset := (filter.PageNumber - 1) * filter.PageSize

	query := r.db.WithContext(ctx).
		Model(&domain.NotificationCampaign{}).
		Where("\"CampaignType\" = ?", "OFFICIAL_BROADCAST").
		Where("\"CreatedByAccountId\" = ?", filter.OwnerAccountID)

	// Lọc theo status – mặc định loại trừ DELETED
	if filter.Status != "" {
		query = query.Where("\"Status\" = ?", strings.ToUpper(filter.Status))
	} else {
		query = query.Where("\"Status\" != ?", "DELETED")
	}

	// Tìm kiếm không phân biệt hoa thường theo Title
	if search := strings.TrimSpace(filter.Search); search != "" {
		query = query.Where("\"Title\" ILIKE ?", "%"+search+"%")
	}

	var total int64
	if err := query.Count(&total).Error; err != nil {
		return nil, 0, err
	}

	var items []*domain.NotificationCampaign
	err := query.
		Order("\"CreatedAt\" DESC").
		Limit(filter.PageSize).
		Offset(offset).
		Find(&items).Error
	if err != nil {
		return nil, 0, err
	}

	return items, total, nil
}

// ListForStudent trả về danh sách broadcast khớp đối tượng sinh viên (Glocal Routing - BR-40).
func (r *campaignRepository) ListForStudent(ctx context.Context, filter ports.StudentBroadcastFilter) ([]*ports.StudentBroadcastItemDto, int64, int64, error) {
	if filter.PageNumber < 1 {
		filter.PageNumber = 1
	}
	if filter.PageSize < 1 || filter.PageSize > 100 {
		filter.PageSize = 20
	}
	offset := (filter.PageNumber - 1) * filter.PageSize

	query := r.db.WithContext(ctx).
		Table(`"Communication"."NotificationCampaigns" AS nc`).
		Where(`nc."CampaignType" = ?`, "OFFICIAL_BROADCAST").
		Where(`nc."Status" IN (?, ?)`, "PUBLISHED", "SENT")

	// Audience Matching (Glocal Routing):
	// Khớp nếu:
	// - ALL
	// - CAMPUS khớp TargetCampusId
	// - MAJOR khớp TargetMajorId
	// - SPECIALIZATION khớp TargetSpecializationId
	// - Hoặc target campus/major cụ thể
	audienceConditions := []string{`nc."AudienceType" = 'ALL'`}
	var audienceArgs []interface{}

	if filter.CampusID != nil && *filter.CampusID > 0 {
		audienceConditions = append(audienceConditions, `(nc."AudienceType" = 'CAMPUS' AND nc."TargetCampusId" = ?)`)
		audienceArgs = append(audienceArgs, *filter.CampusID)
	}
	if filter.MajorID != nil && *filter.MajorID > 0 {
		audienceConditions = append(audienceConditions, `(nc."AudienceType" = 'MAJOR' AND nc."TargetMajorId" = ?)`)
		audienceArgs = append(audienceArgs, *filter.MajorID)
	}
	if filter.SpecializationID != nil && *filter.SpecializationID > 0 {
		audienceConditions = append(audienceConditions, `(nc."AudienceType" = 'SPECIALIZATION' AND nc."TargetSpecializationId" = ?)`)
		audienceArgs = append(audienceArgs, *filter.SpecializationID)
	}
	if filter.CampusID != nil && *filter.CampusID > 0 && filter.MajorID != nil && *filter.MajorID > 0 {
		audienceConditions = append(audienceConditions, `(nc."TargetCampusId" = ? AND nc."TargetMajorId" = ?)`)
		audienceArgs = append(audienceArgs, *filter.CampusID, *filter.MajorID)
	}

	combinedAudienceSQL := "(" + strings.Join(audienceConditions, " OR ") + ")"
	query = query.Where(combinedAudienceSQL, audienceArgs...)

	// Tìm kiếm từ khóa
	if s := strings.TrimSpace(filter.Search); s != "" {
		pattern := "%" + s + "%"
		query = query.Where(`(nc."Title" ILIKE ? OR nc."Body" ILIKE ?)`, pattern, pattern)
	}

	// Lọc bắt buộc / khẩn cấp
	if filter.IsMandatory != nil {
		query = query.Where(`nc."IsMandatory" = ?`, *filter.IsMandatory)
	}

	// Join với Notifications để lấy trạng thái IsRead của sinh viên
	query = query.Joins(`LEFT JOIN "Communication"."Notifications" AS n ON n."NotificationCampaignId" = nc."NotificationCampaignId" AND n."RecipientAccountId" = ?`, filter.AccountID)

	// Lọc theo trạng thái đọc nếu có
	if filter.IsRead != nil {
		if *filter.IsRead {
			query = query.Where(`n."IsRead" = TRUE`)
		} else {
			query = query.Where(`(n."IsRead" IS NULL OR n."IsRead" = FALSE)`)
		}
	}

	var total int64
	if err := query.Count(&total).Error; err != nil {
		return nil, 0, 0, err
	}

	// Đếm số lượng chưa đọc của sinh viên
	var unreadCount int64
	unreadQuery := r.db.WithContext(ctx).
		Table(`"Communication"."NotificationCampaigns" AS nc`).
		Joins(`LEFT JOIN "Communication"."Notifications" AS n ON n."NotificationCampaignId" = nc."NotificationCampaignId" AND n."RecipientAccountId" = ?`, filter.AccountID).
		Where(`nc."CampaignType" = ?`, "OFFICIAL_BROADCAST").
		Where(`nc."Status" IN (?, ?)`, "PUBLISHED", "SENT").
		Where(combinedAudienceSQL, audienceArgs...).
		Where(`(n."IsRead" IS NULL OR n."IsRead" = FALSE)`)
	_ = unreadQuery.Count(&unreadCount).Error

	var items []*ports.StudentBroadcastItemDto
	err := query.
		Select(`
			nc."NotificationCampaignId" AS notification_campaign_id,
			nc."Title" AS title,
			nc."Body" AS body,
			nc."AudienceType" AS audience_type,
			nc."TargetCampusId" AS target_campus_id,
			nc."TargetMajorId" AS target_major_id,
			nc."TargetSpecializationId" AS target_specialization_id,
			nc."DeliveryChannels" AS delivery_channels,
			nc."IsMandatory" AS is_mandatory,
			nc."Status" AS status,
			nc."SentAt" AS sent_at,
			nc."CreatedAt" AS created_at,
			COALESCE(n."IsRead", false) AS is_read,
			n."ReadAt" AS read_at
		`).
		Order(`nc."IsMandatory" DESC, nc."SentAt" DESC NULLS LAST, nc."CreatedAt" DESC`).
		Limit(filter.PageSize).
		Offset(offset).
		Scan(&items).Error
	if err != nil {
		return nil, 0, 0, err
	}

	return items, total, unreadCount, nil
}

// GetDetailForStudent lấy chi tiết broadcast và kiểm tra sinh viên có thuộc audience không (IDOR Guard).
func (r *campaignRepository) GetDetailForStudent(
	ctx context.Context,
	id int64,
	accountID int64,
	campusID, majorID, specID *int64,
) (*ports.StudentBroadcastDetailDto, error) {
	audienceConditions := []string{`nc."AudienceType" = 'ALL'`}
	var audienceArgs []interface{}

	if campusID != nil && *campusID > 0 {
		audienceConditions = append(audienceConditions, `(nc."AudienceType" = 'CAMPUS' AND nc."TargetCampusId" = ?)`)
		audienceArgs = append(audienceArgs, *campusID)
	}
	if majorID != nil && *majorID > 0 {
		audienceConditions = append(audienceConditions, `(nc."AudienceType" = 'MAJOR' AND nc."TargetMajorId" = ?)`)
		audienceArgs = append(audienceArgs, *majorID)
	}
	if specID != nil && *specID > 0 {
		audienceConditions = append(audienceConditions, `(nc."AudienceType" = 'SPECIALIZATION' AND nc."TargetSpecializationId" = ?)`)
		audienceArgs = append(audienceArgs, *specID)
	}
	if campusID != nil && *campusID > 0 && majorID != nil && *majorID > 0 {
		audienceConditions = append(audienceConditions, `(nc."TargetCampusId" = ? AND nc."TargetMajorId" = ?)`)
		audienceArgs = append(audienceArgs, *campusID, *majorID)
	}

	combinedAudienceSQL := "(" + strings.Join(audienceConditions, " OR ") + ")"

	var detail ports.StudentBroadcastDetailDto
	err := r.db.WithContext(ctx).
		Table(`"Communication"."NotificationCampaigns" AS nc`).
		Joins(`LEFT JOIN "Communication"."Notifications" AS n ON n."NotificationCampaignId" = nc."NotificationCampaignId" AND n."RecipientAccountId" = ?`, accountID).
		Where(`nc."NotificationCampaignId" = ?`, id).
		Where(`nc."CampaignType" = ?`, "OFFICIAL_BROADCAST").
		Where(`nc."Status" IN (?, ?)`, "PUBLISHED", "SENT").
		Where(combinedAudienceSQL, audienceArgs...).
		Select(`
			nc."NotificationCampaignId" AS notification_campaign_id,
			nc."CreatedByAccountId" AS created_by_account_id,
			nc."Title" AS title,
			nc."Body" AS body,
			nc."AudienceType" AS audience_type,
			nc."TargetCampusId" AS target_campus_id,
			nc."TargetMajorId" AS target_major_id,
			nc."TargetSpecializationId" AS target_specialization_id,
			nc."DeliveryChannels" AS delivery_channels,
			nc."IsMandatory" AS is_mandatory,
			nc."Status" AS status,
			nc."SentAt" AS sent_at,
			nc."CreatedAt" AS created_at,
			COALESCE(n."IsRead", false) AS is_read,
			n."ReadAt" AS read_at
		`).
		First(&detail).Error

	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, gorm.ErrRecordNotFound
		}
		return nil, err
	}

	return &detail, nil
}

// MarkAsReadForStudent đánh dấu sinh viên đã đọc broadcast.
func (r *campaignRepository) MarkAsReadForStudent(ctx context.Context, campaignID int64, accountID int64) error {
	now := time.Now()
	res := r.db.WithContext(ctx).
		Model(&domain.Notification{}).
		Where(`"NotificationCampaignId" = ? AND "RecipientAccountId" = ?`, campaignID, accountID).
		Updates(map[string]interface{}{
			"IsRead": true,
			"ReadAt": now,
		})
	if res.Error != nil {
		return res.Error
	}

	// Nếu chưa có notification được tạo sẵn cho student này, thêm một bản ghi notification để ghi nhận trạng thái đã đọc
	if res.RowsAffected == 0 {
		var campaign domain.NotificationCampaign
		if err := r.db.WithContext(ctx).First(&campaign, campaignID).Error; err == nil {
			notif := domain.Notification{
				NotificationCampaignId: &campaignID,
				RecipientAccountId:     accountID,
				NotificationType:       "OFFICIAL_BROADCAST",
				Title:                  campaign.Title,
				Body:                   campaign.Body,
				IsMandatory:            campaign.IsMandatory,
				IsRead:                 true,
				ReadAt:                 &now,
				CreatedAt:              now,
			}
			_ = r.db.WithContext(ctx).Create(&notif).Error
		}
	}

	return nil
}
