package services

import (
	"context"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
)

type bookmarkService struct {
	bookmarkRepo ports.IBookmarkRepository
	targetRepo   ports.IEngagementTargetRepository
	accountRepo  ports.IEngagementAccountRepository
}

func NewBookmarkService(
	bookmarkRepo ports.IBookmarkRepository,
	targetRepo ports.IEngagementTargetRepository,
	accountRepo ports.IEngagementAccountRepository,
) ports.IBookmarkService {
	return &bookmarkService{
		bookmarkRepo: bookmarkRepo,
		targetRepo:   targetRepo,
		accountRepo:  accountRepo,
	}
}

func (s *bookmarkService) getOrCreateAccount(ctx context.Context, userId int64) (*domain.EngagementAccount, error) {
	account, err := s.accountRepo.GetByUserId(ctx, userId)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if account == nil {
		account = &domain.EngagementAccount{
			UserId:          userId,
			ReputationScore: 0,
			IsActive:        true,
			CreatedAt:       time.Now(),
			UpdatedAt:       time.Now(),
		}
		if err := s.accountRepo.Create(ctx, account); err != nil {
			return nil, domain.ErrInternal
		}
	}
	return account, nil
}

func (s *bookmarkService) getOrCreateTarget(ctx context.Context, targetType string, externalTargetId int64) (*domain.EngagementTarget, error) {
	target, err := s.targetRepo.GetByExternalIdAndType(ctx, externalTargetId, targetType)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if target == nil {
		target = &domain.EngagementTarget{
			TargetType:       targetType,
			ExternalTargetId: externalTargetId,
			IsActive:         true,
			CreatedAt:        time.Now(),
			UpdatedAt:        time.Now(),
		}
		if err := s.targetRepo.Create(ctx, target); err != nil {
			return nil, domain.ErrInternal
		}
	}
	return target, nil
}

func (s *bookmarkService) AddBookmark(ctx context.Context, userId int64, req domain.AddBookmarkRequest) (*domain.BookmarkResponse, error) {
	if err := domain.ValidateUserId(userId); err != nil {
		return nil, err
	}

	sanitizedNote, err := domain.ValidateAddBookmarkRequest(&req)
	if err != nil {
		return nil, err
	}

	account, err := s.getOrCreateAccount(ctx, userId)
	if err != nil {
		return nil, err
	}

	target, err := s.getOrCreateTarget(ctx, req.TargetType, req.ExternalTargetId)
	if err != nil {
		return nil, err
	}

	existing, err := s.bookmarkRepo.GetByAccountAndTarget(ctx, account.EngagementAccountId, target.EngagementTargetId)
	if err != nil {
		return nil, domain.ErrInternal
	}

	if existing != nil {
		// Active bookmark already exists -> Conflict
		if existing.RemovedAt == nil {
			return nil, domain.ErrDuplicateBookmark
		}

		// Previously soft-deleted bookmark -> Reactivate
		restored, err := s.bookmarkRepo.Restore(ctx, existing.BookmarkId, sanitizedNote)
		if err != nil {
			return nil, domain.ErrInternal
		}

		noteStr := ""
		if restored.Note != nil {
			noteStr = *restored.Note
		}

		return &domain.BookmarkResponse{
			BookmarkId:          restored.BookmarkId,
			EngagementTargetId:  restored.EngagementTargetId,
			EngagementAccountId: restored.EngagementAccountId,
			TargetType:          target.TargetType,
			ExternalTargetId:    target.ExternalTargetId,
			Note:                noteStr,
			CreatedAt:           restored.CreatedAt,
		}, nil
	}

	bookmark := &domain.Bookmark{
		EngagementTargetId:  target.EngagementTargetId,
		EngagementAccountId: account.EngagementAccountId,
		Note:                sanitizedNote,
		CreatedAt:           time.Now(),
	}

	if err := s.bookmarkRepo.Create(ctx, bookmark); err != nil {
		return nil, domain.ErrInternal
	}

	noteStr := ""
	if bookmark.Note != nil {
		noteStr = *bookmark.Note
	}

	return &domain.BookmarkResponse{
		BookmarkId:          bookmark.BookmarkId,
		EngagementTargetId:  bookmark.EngagementTargetId,
		EngagementAccountId: bookmark.EngagementAccountId,
		TargetType:          target.TargetType,
		ExternalTargetId:    target.ExternalTargetId,
		Note:                noteStr,
		CreatedAt:           bookmark.CreatedAt,
	}, nil
}

func (s *bookmarkService) RemoveBookmark(ctx context.Context, userId int64, bookmarkId int64) error {
	if err := domain.ValidateUserId(userId); err != nil {
		return err
	}
	if err := domain.ValidateBookmarkId(bookmarkId); err != nil {
		return err
	}

	account, err := s.accountRepo.GetByUserId(ctx, userId)
	if err != nil {
		return domain.ErrInternal
	}
	if account == nil {
		return domain.ErrNotFound
	}

	err = s.bookmarkRepo.Delete(ctx, bookmarkId, account.EngagementAccountId)
	if err != nil {
		return err // ErrNotFound or other DB error
	}
	return nil
}

func mapBookmarksToResponses(bookmarks []domain.Bookmark) []domain.BookmarkResponse {
	var responses []domain.BookmarkResponse
	for _, b := range bookmarks {
		targetType := ""
		externalTargetId := int64(0)
		if b.EngagementTarget != nil {
			targetType = b.EngagementTarget.TargetType
			externalTargetId = b.EngagementTarget.ExternalTargetId
		}

		note := ""
		if b.Note != nil {
			note = *b.Note
		}

		responses = append(responses, domain.BookmarkResponse{
			BookmarkId:          b.BookmarkId,
			EngagementTargetId:  b.EngagementTargetId,
			EngagementAccountId: b.EngagementAccountId,
			TargetType:          targetType,
			ExternalTargetId:    externalTargetId,
			Note:                note,
			CreatedAt:           b.CreatedAt,
		})
	}
	if responses == nil {
		return []domain.BookmarkResponse{}
	}
	return responses
}

func (s *bookmarkService) ViewBookmarksList(ctx context.Context, userId int64) ([]domain.BookmarkResponse, error) {
	if err := domain.ValidateUserId(userId); err != nil {
		return nil, err
	}

	account, err := s.accountRepo.GetByUserId(ctx, userId)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if account == nil {
		return []domain.BookmarkResponse{}, nil
	}

	bookmarks, err := s.bookmarkRepo.GetByAccountId(ctx, account.EngagementAccountId)
	if err != nil {
		return nil, domain.ErrInternal
	}

	return mapBookmarksToResponses(bookmarks), nil
}

func (s *bookmarkService) FilterBookmarksByType(ctx context.Context, userId int64, targetType string) ([]domain.BookmarkResponse, error) {
	if err := domain.ValidateUserId(userId); err != nil {
		return nil, err
	}

	canonicalType, err := domain.NormalizeTargetType(targetType)
	if err != nil {
		return nil, err
	}

	account, err := s.accountRepo.GetByUserId(ctx, userId)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if account == nil {
		return []domain.BookmarkResponse{}, nil
	}

	bookmarks, err := s.bookmarkRepo.GetByAccountIdAndType(ctx, account.EngagementAccountId, canonicalType)
	if err != nil {
		return nil, domain.ErrInternal
	}

	return mapBookmarksToResponses(bookmarks), nil
}
