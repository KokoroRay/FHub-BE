package repositories

import (
	"context"
	"errors"
	"strings"

	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"gorm.io/gorm"
)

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

// List trả về danh sách broadcasts với filter và phân trang.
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
