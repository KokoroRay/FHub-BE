package ports

import (
	"context"

	"github.com/fhub/interaction-service/internal/core/domain"
)

// IBookmarkRepository defines database operations for Bookmarks
type IBookmarkRepository interface {
	Create(ctx context.Context, bookmark *domain.Bookmark) error
	Delete(ctx context.Context, bookmarkId int64, accountId int64) error
	GetById(ctx context.Context, bookmarkId int64) (*domain.Bookmark, error)
	GetByAccountId(ctx context.Context, accountId int64) ([]domain.Bookmark, error)
	GetByAccountIdAndType(ctx context.Context, accountId int64, targetType string) ([]domain.Bookmark, error)
	CheckExists(ctx context.Context, accountId int64, targetId int64) (bool, error)
}

// IEngagementTargetRepository defines database operations for Engagement Targets
type IEngagementTargetRepository interface {
	GetByExternalIdAndType(ctx context.Context, externalTargetId int64, targetType string) (*domain.EngagementTarget, error)
	Create(ctx context.Context, target *domain.EngagementTarget) error
}

// IEngagementAccountRepository defines database operations for Engagement Accounts
type IEngagementAccountRepository interface {
	GetByUserId(ctx context.Context, userId int64) (*domain.EngagementAccount, error)
	Create(ctx context.Context, account *domain.EngagementAccount) error
}
