package services

import (
	"context"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
)

type bookmarkService struct {
	bookmarkRepo      ports.IBookmarkRepository
	targetRepo        ports.IEngagementTargetRepository
	accountRepo       ports.IEngagementAccountRepository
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
	if req.TargetType == "" || req.ExternalTargetId <= 0 {
		return nil, domain.ErrInvalidInput
	}

	account, err := s.getOrCreateAccount(ctx, userId)
	if err != nil {
		return nil, err
	}

	target, err := s.getOrCreateTarget(ctx, req.TargetType, req.ExternalTargetId)
	if err != nil {
		return nil, err
	}

	exists, err := s.bookmarkRepo.CheckExists(ctx, account.EngagementAccountId, target.EngagementTargetId)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if exists {
		return nil, domain.ErrDuplicateBookmark
	}

	notePtr := &req.Note
	if req.Note == "" {
		notePtr = nil
	}

	bookmark := &domain.Bookmark{
		EngagementTargetId:  target.EngagementTargetId,
		EngagementAccountId: account.EngagementAccountId,
		Note:                notePtr,
		CreatedAt:           time.Now(),
	}

	if err := s.bookmarkRepo.Create(ctx, bookmark); err != nil {
		return nil, domain.ErrInternal
	}

	return &domain.BookmarkResponse{
		BookmarkId:          bookmark.BookmarkId,
		EngagementTargetId:  bookmark.EngagementTargetId,
		EngagementAccountId: bookmark.EngagementAccountId,
		TargetType:          target.TargetType,
		ExternalTargetId:    target.ExternalTargetId,
		Note:                req.Note,
		CreatedAt:           bookmark.CreatedAt,
	}, nil
}

func (s *bookmarkService) RemoveBookmark(ctx context.Context, userId int64, bookmarkId int64) error {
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
	if targetType == "" {
		return nil, domain.ErrInvalidInput
	}

	account, err := s.accountRepo.GetByUserId(ctx, userId)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if account == nil {
		return []domain.BookmarkResponse{}, nil
	}

	bookmarks, err := s.bookmarkRepo.GetByAccountIdAndType(ctx, account.EngagementAccountId, targetType)
	if err != nil {
		return nil, domain.ErrInternal
	}

	return mapBookmarksToResponses(bookmarks), nil
}
