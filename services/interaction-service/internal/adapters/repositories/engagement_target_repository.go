package repositories

import (
	"context"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"gorm.io/gorm"
)

// engagementTargetRepository triển khai thao tác cơ sở dữ liệu cho bảng EngagementTargets bằng GORM
type engagementTargetRepository struct {
	db *gorm.DB
}

// NewEngagementTargetRepository khởi tạo engagementTargetRepository
func NewEngagementTargetRepository(db *gorm.DB) ports.IEngagementTargetRepository {
	return &engagementTargetRepository{db: db}
}

// GetByExternalIdAndType tìm đối tượng tương tác theo ExternalTargetId và TargetType
func (r *engagementTargetRepository) GetByExternalIdAndType(ctx context.Context, externalTargetId int64, targetType string) (*domain.EngagementTarget, error) {
	var target domain.EngagementTarget
	err := r.db.WithContext(ctx).Where(`"ExternalTargetId" = ? AND "TargetType" = ?`, externalTargetId, targetType).First(&target).Error
	if err != nil {
		if err == gorm.ErrRecordNotFound {
			return nil, nil
		}
		return nil, err
	}
	return &target, nil
}

// Create thêm mới một bản ghi đối tượng tương tác
func (r *engagementTargetRepository) Create(ctx context.Context, target *domain.EngagementTarget) error {
	return r.db.WithContext(ctx).Create(target).Error
}
