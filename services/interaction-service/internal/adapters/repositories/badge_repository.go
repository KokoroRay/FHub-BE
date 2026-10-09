package repositories

import (
	"context"
	"strings"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"gorm.io/gorm"
)

type badgeRepository struct {
	db *gorm.DB
}

func NewBadgeRepository(db *gorm.DB) ports.IBadgeRepository {
	return &badgeRepository{db: db}
}

func (r *badgeRepository) GetById(ctx context.Context, badgeId int64) (*domain.Badge, error) {
	var badge domain.Badge
	err := r.db.WithContext(ctx).Where("\"BadgeId\" = ?", badgeId).First(&badge).Error
	if err != nil {
		if err == gorm.ErrRecordNotFound {
			return nil, nil
		}
		return nil, err
	}
	return &badge, nil
}

func (r *badgeRepository) GetByCode(ctx context.Context, badgeCode string) (*domain.Badge, error) {
	var badge domain.Badge
	err := r.db.WithContext(ctx).Where("\"BadgeCode\" = ?", badgeCode).First(&badge).Error
	if err != nil {
		if err == gorm.ErrRecordNotFound {
			return nil, nil
		}
		return nil, err
	}
	return &badge, nil
}

// sortBadgeColumnMap maps public sort_by param values to actual DB column names
var sortBadgeColumnMap = map[string]string{
	"badge_id":       "\"BadgeId\"",
	"badge_code":     "\"BadgeCode\"",
	"badge_name":     "\"BadgeName\"",
	"criteria_type":  "\"CriteriaType\"",
	"criteria_value": "\"CriteriaValue\"",
	"created_at":     "\"CreatedAt\"",
	"updated_at":     "\"UpdatedAt\"",
}

func (r *badgeRepository) List(ctx context.Context, params domain.BadgeListParams) ([]domain.Badge, int64, error) {
	query := r.db.WithContext(ctx).Model(&domain.Badge{})

	// --- Filters ---
	if params.IsActive != nil {
		query = query.Where("\"IsActive\" = ?", *params.IsActive)
	}
	if strings.TrimSpace(params.CriteriaType) != "" {
		query = query.Where("\"CriteriaType\" = ?", strings.ToUpper(strings.TrimSpace(params.CriteriaType)))
	}
	if strings.TrimSpace(params.Keyword) != "" {
		kw := "%" + strings.TrimSpace(params.Keyword) + "%"
		query = query.Where("\"BadgeCode\" ILIKE ? OR \"BadgeName\" ILIKE ?", kw, kw)
	}

	// --- Total count (before pagination) ---
	var total int64
	if err := query.Count(&total).Error; err != nil {
		return nil, 0, err
	}

	// --- Sort ---
	sortCol, ok := sortBadgeColumnMap[params.SortBy]
	if !ok {
		sortCol = "\"BadgeId\""
	}
	sortDir := "ASC"
	if strings.ToLower(params.SortDir) == "desc" {
		sortDir = "DESC"
	}
	query = query.Order(sortCol + " " + sortDir)

	// --- Pagination ---
	page := params.Page
	if page < 1 {
		page = 1
	}
	pageSize := params.PageSize
	if pageSize < 1 {
		pageSize = 20
	}
	if pageSize > 100 {
		pageSize = 100
	}
	offset := (page - 1) * pageSize
	query = query.Limit(pageSize).Offset(offset)

	// --- Fetch ---
	var badges []domain.Badge
	if err := query.Find(&badges).Error; err != nil {
		return nil, 0, err
	}

	return badges, total, nil
}

func (r *badgeRepository) ListActive(ctx context.Context) ([]domain.Badge, error) {
	active := true
	badges, _, err := r.List(ctx, domain.BadgeListParams{IsActive: &active})
	return badges, err
}

func (r *badgeRepository) Create(ctx context.Context, badge *domain.Badge) error {
	return r.db.WithContext(ctx).Create(badge).Error
}

func (r *badgeRepository) Update(ctx context.Context, badge *domain.Badge) error {
	badge.UpdatedAt = time.Now().UTC()
	return r.db.WithContext(ctx).Save(badge).Error
}

func (r *badgeRepository) Delete(ctx context.Context, badgeId int64) error {
	return r.db.WithContext(ctx).Where("\"BadgeId\" = ?", badgeId).Delete(&domain.Badge{}).Error
}
