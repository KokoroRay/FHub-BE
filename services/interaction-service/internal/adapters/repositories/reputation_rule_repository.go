package repositories

import (
	"context"
	"strings"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"gorm.io/gorm"
)

// reputationRuleRepository triển khai thao tác cơ sở dữ liệu cho bảng ReputationRules bằng GORM
type reputationRuleRepository struct {
	db *gorm.DB
}

// NewReputationRuleRepository khởi tạo reputationRuleRepository
func NewReputationRuleRepository(db *gorm.DB) ports.IReputationRuleRepository {
	return &reputationRuleRepository{db: db}
}

// GetById tìm quy tắc Karma theo ReputationRuleId
func (r *reputationRuleRepository) GetById(ctx context.Context, id int64) (*domain.ReputationRule, error) {
	var rule domain.ReputationRule
	err := r.db.WithContext(ctx).Where("\"ReputationRuleId\" = ?", id).First(&rule).Error
	if err != nil {
		if err == gorm.ErrRecordNotFound {
			return nil, nil
		}
		return nil, err
	}
	return &rule, nil
}

// GetByCode tìm quy tắc Karma theo mã RuleCode
func (r *reputationRuleRepository) GetByCode(ctx context.Context, code string) (*domain.ReputationRule, error) {
	var rule domain.ReputationRule
	err := r.db.WithContext(ctx).Where("\"RuleCode\" = ?", code).First(&rule).Error
	if err != nil {
		if err == gorm.ErrRecordNotFound {
			return nil, nil
		}
		return nil, err
	}
	return &rule, nil
}

// sortColumnMap ánh xạ tham số sort_by công khai sang tên cột thực tế trong cơ sở dữ liệu
var sortColumnMap = map[string]string{
	"rule_id":      "\"ReputationRuleId\"",
	"rule_code":    "\"RuleCode\"",
	"rule_name":    "\"RuleName\"",
	"event_type":   "\"EventType\"",
	"points_delta": "\"PointsDelta\"",
	"created_at":   "\"CreatedAt\"",
	"updated_at":   "\"UpdatedAt\"",
}

// List truy vấn danh sách quy tắc Karma có lọc, sắp xếp và phân trang
func (r *reputationRuleRepository) List(ctx context.Context, params domain.ReputationRulesListParams) ([]domain.ReputationRule, int64, error) {
	query := r.db.WithContext(ctx).Model(&domain.ReputationRule{})

	// Áp dụng các bộ lọc
	if params.IsActive != nil {
		query = query.Where("\"IsActive\" = ?", *params.IsActive)
	}
	if strings.TrimSpace(params.EventType) != "" {
		query = query.Where("\"EventType\" = ?", strings.ToUpper(strings.TrimSpace(params.EventType)))
	}
	if strings.TrimSpace(params.Keyword) != "" {
		kw := "%" + strings.TrimSpace(params.Keyword) + "%"
		query = query.Where("\"RuleCode\" ILIKE ? OR \"RuleName\" ILIKE ?", kw, kw)
	}

	// Đếm tổng số bản ghi trước khi phân trang
	var total int64
	if err := query.Count(&total).Error; err != nil {
		return nil, 0, err
	}

	// Sắp xếp kết quả
	sortCol, ok := sortColumnMap[params.SortBy]
	if !ok {
		sortCol = "\"ReputationRuleId\""
	}
	sortDir := "ASC"
	if strings.ToLower(params.SortDir) == "desc" {
		sortDir = "DESC"
	}
	query = query.Order(sortCol + " " + sortDir)

	// Phân trang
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

	// Thực thi truy vấn lấy dữ liệu
	var rules []domain.ReputationRule
	if err := query.Find(&rules).Error; err != nil {
		return nil, 0, err
	}

	return rules, total, nil
}

// ListActive lấy danh sách các quy tắc Karma đang hoạt động
func (r *reputationRuleRepository) ListActive(ctx context.Context) ([]domain.ReputationRule, error) {
	isActive := true
	rules, _, err := r.List(ctx, domain.ReputationRulesListParams{IsActive: &isActive})
	return rules, err
}

// Create thêm mới một quy tắc Karma
func (r *reputationRuleRepository) Create(ctx context.Context, rule *domain.ReputationRule) error {
	return r.db.WithContext(ctx).Create(rule).Error
}

// Update cập nhật thông tin quy tắc Karma
func (r *reputationRuleRepository) Update(ctx context.Context, rule *domain.ReputationRule) error {
	rule.UpdatedAt = time.Now().UTC()
	return r.db.WithContext(ctx).Save(rule).Error
}
