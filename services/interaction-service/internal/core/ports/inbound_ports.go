package ports

import (
	"context"

	"github.com/fhub/interaction-service/internal/core/domain"
)

// IBookmarkService defines the use cases for bookmark management
type IBookmarkService interface {
	AddBookmark(ctx context.Context, userId int64, req domain.AddBookmarkRequest) (*domain.BookmarkResponse, error)
	RemoveBookmark(ctx context.Context, userId int64, bookmarkId int64) error
	ViewBookmarksList(ctx context.Context, userId int64) ([]domain.BookmarkResponse, error)
	FilterBookmarksByType(ctx context.Context, userId int64, targetType string) ([]domain.BookmarkResponse, error)
}
