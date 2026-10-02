package services_test

import (
	"context"
	"testing"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/services"
)

// Mocks

type MockBookmarkRepo struct {
	checkExistsResult bool
	checkExistsError  error
	createError       error
	deleteError       error
	getByAccResult    []domain.Bookmark
	getByAccError     error
	getByAccTypeError error
}

func (m *MockBookmarkRepo) Create(ctx context.Context, bookmark *domain.Bookmark) error {
	bookmark.BookmarkId = 1
	return m.createError
}

func (m *MockBookmarkRepo) Delete(ctx context.Context, bookmarkId int64, accountId int64) error {
	return m.deleteError
}

func (m *MockBookmarkRepo) GetById(ctx context.Context, bookmarkId int64) (*domain.Bookmark, error) {
	return nil, nil // not used in tests yet
}

func (m *MockBookmarkRepo) GetByAccountId(ctx context.Context, accountId int64) ([]domain.Bookmark, error) {
	return m.getByAccResult, m.getByAccError
}

func (m *MockBookmarkRepo) GetByAccountIdAndType(ctx context.Context, accountId int64, targetType string) ([]domain.Bookmark, error) {
	return m.getByAccResult, m.getByAccTypeError
}

func (m *MockBookmarkRepo) CheckExists(ctx context.Context, accountId int64, targetId int64) (bool, error) {
	return m.checkExistsResult, m.checkExistsError
}

type MockEngagementTargetRepo struct {
	getResult *domain.EngagementTarget
	getError  error
	createErr error
}

func (m *MockEngagementTargetRepo) GetByExternalIdAndType(ctx context.Context, externalTargetId int64, targetType string) (*domain.EngagementTarget, error) {
	return m.getResult, m.getError
}
func (m *MockEngagementTargetRepo) Create(ctx context.Context, target *domain.EngagementTarget) error {
	target.EngagementTargetId = 1
	return m.createErr
}

type MockEngagementAccountRepo struct {
	getResult *domain.EngagementAccount
	getError  error
	createErr error
}

func (m *MockEngagementAccountRepo) GetByUserId(ctx context.Context, userId int64) (*domain.EngagementAccount, error) {
	return m.getResult, m.getError
}
func (m *MockEngagementAccountRepo) GetById(ctx context.Context, accountId int64) (*domain.EngagementAccount, error) {
	return m.getResult, m.getError
}
func (m *MockEngagementAccountRepo) Create(ctx context.Context, account *domain.EngagementAccount) error {
	account.EngagementAccountId = 1
	return m.createErr
}
func (m *MockEngagementAccountRepo) Update(ctx context.Context, account *domain.EngagementAccount) error {
	return nil
}
func (m *MockEngagementAccountRepo) UpdateScore(ctx context.Context, accountId int64, delta int) (*domain.EngagementAccount, error) {
	if m.getResult != nil {
		m.getResult.ReputationScore += delta
	}
	return m.getResult, nil
}

// Tests

func TestAddBookmark_Success(t *testing.T) {
	mockBRepo := &MockBookmarkRepo{}
	mockTRepo := &MockEngagementTargetRepo{
		getResult: &domain.EngagementTarget{EngagementTargetId: 10, TargetType: "Article", ExternalTargetId: 100},
	}
	mockARepo := &MockEngagementAccountRepo{
		getResult: &domain.EngagementAccount{EngagementAccountId: 20, UserId: 1},
	}

	svc := services.NewBookmarkService(mockBRepo, mockTRepo, mockARepo)

	req := domain.AddBookmarkRequest{TargetType: "Article", ExternalTargetId: 100, Note: "test"}
	res, err := svc.AddBookmark(context.Background(), 1, req)

	if err != nil {
		t.Fatalf("Expected no error, got %v", err)
	}
	if res.BookmarkId != 1 || res.EngagementTargetId != 10 || res.Note != "test" {
		t.Errorf("Unexpected response: %+v", res)
	}
}

func TestAddBookmark_Duplicate(t *testing.T) {
	mockBRepo := &MockBookmarkRepo{checkExistsResult: true}
	mockTRepo := &MockEngagementTargetRepo{
		getResult: &domain.EngagementTarget{EngagementTargetId: 10, TargetType: "Article", ExternalTargetId: 100},
	}
	mockARepo := &MockEngagementAccountRepo{
		getResult: &domain.EngagementAccount{EngagementAccountId: 20, UserId: 1},
	}

	svc := services.NewBookmarkService(mockBRepo, mockTRepo, mockARepo)

	req := domain.AddBookmarkRequest{TargetType: "Article", ExternalTargetId: 100, Note: "test"}
	_, err := svc.AddBookmark(context.Background(), 1, req)

	if err != domain.ErrDuplicateBookmark {
		t.Fatalf("Expected ErrDuplicateBookmark, got %v", err)
	}
}

func TestRemoveBookmark_Success(t *testing.T) {
	mockBRepo := &MockBookmarkRepo{}
	mockTRepo := &MockEngagementTargetRepo{}
	mockARepo := &MockEngagementAccountRepo{
		getResult: &domain.EngagementAccount{EngagementAccountId: 20, UserId: 1},
	}

	svc := services.NewBookmarkService(mockBRepo, mockTRepo, mockARepo)
	err := svc.RemoveBookmark(context.Background(), 1, 1)

	if err != nil {
		t.Fatalf("Expected no error, got %v", err)
	}
}

func TestViewBookmarksList_Success(t *testing.T) {
	target := &domain.EngagementTarget{TargetType: "Article", ExternalTargetId: 100}
	mockBRepo := &MockBookmarkRepo{
		getByAccResult: []domain.Bookmark{
			{BookmarkId: 1, EngagementTargetId: 10, EngagementAccountId: 20, EngagementTarget: target},
		},
	}
	mockTRepo := &MockEngagementTargetRepo{}
	mockARepo := &MockEngagementAccountRepo{
		getResult: &domain.EngagementAccount{EngagementAccountId: 20, UserId: 1},
	}

	svc := services.NewBookmarkService(mockBRepo, mockTRepo, mockARepo)
	res, err := svc.ViewBookmarksList(context.Background(), 1)

	if err != nil {
		t.Fatalf("Expected no error, got %v", err)
	}
	if len(res) != 1 {
		t.Fatalf("Expected 1 result, got %v", len(res))
	}
	if res[0].TargetType != "Article" {
		t.Errorf("Expected TargetType Article, got %v", res[0].TargetType)
	}
}

func TestFilterBookmarksByType_Success(t *testing.T) {
	target := &domain.EngagementTarget{TargetType: "Article", ExternalTargetId: 100}
	mockBRepo := &MockBookmarkRepo{
		getByAccResult: []domain.Bookmark{
			{BookmarkId: 1, EngagementTargetId: 10, EngagementAccountId: 20, EngagementTarget: target},
		},
	}
	mockTRepo := &MockEngagementTargetRepo{}
	mockARepo := &MockEngagementAccountRepo{
		getResult: &domain.EngagementAccount{EngagementAccountId: 20, UserId: 1},
	}

	svc := services.NewBookmarkService(mockBRepo, mockTRepo, mockARepo)
	res, err := svc.FilterBookmarksByType(context.Background(), 1, "Article")

	if err != nil {
		t.Fatalf("Expected no error, got %v", err)
	}
	if len(res) != 1 {
		t.Fatalf("Expected 1 result, got %v", len(res))
	}
}
