package repositories

import (
	"context"
	"strings"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"gorm.io/gorm"
)

type reputationRuleRepository struct {
	db *gorm.DB
}

func NewReputationRuleRepository(db *gorm.DB) ports.IReputationRuleRepository {
	return &reputationRuleRepository{db: db}
}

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

// sortColumnMap maps public sort_by param values to actual DB column names
var sortColumnMap = map[string]string{
	"rule_id":      "\"ReputationRuleId\"",
	"rule_code":    "\"RuleCode\"",
	"rule_name":    "\"RuleName\"",
	"event_type":   "\"EventType\"",
	"points_delta": "\"PointsDelta\"",
	"created_at":   "\"CreatedAt\"",
	"updated_at":   "\"UpdatedAt\"",
}

func (r *reputationRuleRepository) List(ctx context.Context, params domain.ReputationRulesListParams) ([]domain.ReputationRule, int64, error) {
	query := r.db.WithContext(ctx).Model(&domain.ReputationRule{})

	// --- Filters ---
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

	// --- Total count (before pagination) ---
	var total int64
	if err := query.Count(&total).Error; err != nil {
		return nil, 0, err
	}

	// --- Sort ---
	sortCol, ok := sortColumnMap[params.SortBy]
	if !ok {
		sortCol = "\"ReputationRuleId\""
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
	var rules []domain.ReputationRule
	if err := query.Find(&rules).Error; err != nil {
		return nil, 0, err
	}

	return rules, total, nil
}

func (r *reputationRuleRepository) ListActive(ctx context.Context) ([]domain.ReputationRule, error) {
	isActive := true
	rules, _, err := r.List(ctx, domain.ReputationRulesListParams{IsActive: &isActive})
	return rules, err
}

func (r *reputationRuleRepository) Create(ctx context.Context, rule *domain.ReputationRule) error {
	return r.db.WithContext(ctx).Create(rule).Error
}

func (r *reputationRuleRepository) Update(ctx context.Context, rule *domain.ReputationRule) error {
	rule.UpdatedAt = time.Now().UTC()
	return r.db.WithContext(ctx).Save(rule).Error
}
