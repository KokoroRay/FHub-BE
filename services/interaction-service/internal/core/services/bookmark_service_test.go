package services_test

import (
	"context"
	"errors"
	"strings"
	"testing"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/services"
)

// MockBookmarkRepo implements ports.IBookmarkRepository for unit testing
type MockBookmarkRepo struct {
	checkExistsResult     bool
	checkExistsError      error
	createError           error
	deleteError           error
	getByIdResult         *domain.Bookmark
	getByIdError          error
	getByAccResult        []domain.Bookmark
	getByAccError         error
	getByAccTypeResult    []domain.Bookmark
	getByAccTypeError     error
	getByAccTargetResult  *domain.Bookmark
	getByAccTargetError   error
	restoreResult         *domain.Bookmark
	restoreError          error
	lastCreatedBookmark   *domain.Bookmark
	lastRestoredBookmarkId int64
}

func (m *MockBookmarkRepo) Create(ctx context.Context, bookmark *domain.Bookmark) error {
	if m.createError != nil {
		return m.createError
	}
	bookmark.BookmarkId = 1
	m.lastCreatedBookmark = bookmark
	return nil
}

func (m *MockBookmarkRepo) Delete(ctx context.Context, bookmarkId int64, accountId int64) error {
	return m.deleteError
}

func (m *MockBookmarkRepo) GetById(ctx context.Context, bookmarkId int64) (*domain.Bookmark, error) {
	return m.getByIdResult, m.getByIdError
}

func (m *MockBookmarkRepo) GetByAccountId(ctx context.Context, accountId int64) ([]domain.Bookmark, error) {
	return m.getByAccResult, m.getByAccError
}

func (m *MockBookmarkRepo) GetByAccountIdAndType(ctx context.Context, accountId int64, targetType string) ([]domain.Bookmark, error) {
	return m.getByAccTypeResult, m.getByAccTypeError
}

func (m *MockBookmarkRepo) CheckExists(ctx context.Context, accountId int64, targetId int64) (bool, error) {
	return m.checkExistsResult, m.checkExistsError
}

func (m *MockBookmarkRepo) GetByAccountAndTarget(ctx context.Context, accountId int64, targetId int64) (*domain.Bookmark, error) {
	return m.getByAccTargetResult, m.getByAccTargetError
}

func (m *MockBookmarkRepo) Restore(ctx context.Context, bookmarkId int64, note *string) (*domain.Bookmark, error) {
	if m.restoreError != nil {
		return nil, m.restoreError
	}
	m.lastRestoredBookmarkId = bookmarkId
	if m.restoreResult != nil {
		return m.restoreResult, nil
	}
	return &domain.Bookmark{
		BookmarkId:          bookmarkId,
		EngagementTargetId:  10,
		EngagementAccountId: 20,
		Note:                note,
		CreatedAt:           time.Now(),
		RemovedAt:           nil,
	}, nil
}

// MockEngagementTargetRepo implements ports.IEngagementTargetRepository
type MockEngagementTargetRepo struct {
	getResult *domain.EngagementTarget
	getError  error
	createErr error
}

func (m *MockEngagementTargetRepo) GetByExternalIdAndType(ctx context.Context, externalTargetId int64, targetType string) (*domain.EngagementTarget, error) {
	return m.getResult, m.getError
}

func (m *MockEngagementTargetRepo) Create(ctx context.Context, target *domain.EngagementTarget) error {
	if m.createErr != nil {
		return m.createErr
	}
	target.EngagementTargetId = 10
	return nil
}

// MockEngagementAccountRepo implements ports.IEngagementAccountRepository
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
	if m.createErr != nil {
		return m.createErr
	}
	account.EngagementAccountId = 20
	return nil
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

// ========================
// 1. ADD BOOKMARK TESTS
// ========================

func TestAddBookmark_Success(t *testing.T) {
	mockBRepo := &MockBookmarkRepo{}
	mockTRepo := &MockEngagementTargetRepo{
		getResult: &domain.EngagementTarget{EngagementTargetId: 10, TargetType: "Article", ExternalTargetId: 100},
	}
	mockARepo := &MockEngagementAccountRepo{
		getResult: &domain.EngagementAccount{EngagementAccountId: 20, UserId: 1},
	}

	svc := services.NewBookmarkService(mockBRepo, mockTRepo, mockARepo)

	req := domain.AddBookmarkRequest{
		TargetType:       "Article",
		ExternalTargetId: 100,
		Note:             "Bài viết hữu ích về kiến trúc phần mềm",
	}
	res, err := svc.AddBookmark(context.Background(), 1, req)

	if err != nil {
		t.Fatalf("Expected no error, got %v", err)
	}
	if res.BookmarkId != 1 || res.EngagementTargetId != 10 || res.TargetType != "Article" || res.ExternalTargetId != 100 {
		t.Errorf("Unexpected response: %+v", res)
	}
	if res.Note != "Bài viết hữu ích về kiến trúc phần mềm" {
		t.Errorf("Unexpected note: %s", res.Note)
	}
}

func TestAddBookmark_AllowedTargetTypes(t *testing.T) {
	validTypes := []string{"Article", "Question", "Answer", "CourseReview", "StudyMaterial", "Series", "article", "question"}

	for _, tt := range validTypes {
		t.Run("Type_"+tt, func(t *testing.T) {
			mockBRepo := &MockBookmarkRepo{}
			mockTRepo := &MockEngagementTargetRepo{
				getResult: &domain.EngagementTarget{EngagementTargetId: 10, TargetType: tt, ExternalTargetId: 50},
			}
			mockARepo := &MockEngagementAccountRepo{
				getResult: &domain.EngagementAccount{EngagementAccountId: 20, UserId: 1},
			}

			svc := services.NewBookmarkService(mockBRepo, mockTRepo, mockARepo)
			req := domain.AddBookmarkRequest{TargetType: tt, ExternalTargetId: 50}
			res, err := svc.AddBookmark(context.Background(), 1, req)

			if err != nil {
				t.Fatalf("Expected valid target type %q to succeed, got %v", tt, err)
			}
			if res == nil {
				t.Fatal("Expected non-nil response")
			}
		})
	}
}

func TestAddBookmark_ConsecutiveSpacesInNote_Normalized(t *testing.T) {
	mockBRepo := &MockBookmarkRepo{}
	mockTRepo := &MockEngagementTargetRepo{
		getResult: &domain.EngagementTarget{EngagementTargetId: 10, TargetType: "Article", ExternalTargetId: 100},
	}
	mockARepo := &MockEngagementAccountRepo{
		getResult: &domain.EngagementAccount{EngagementAccountId: 20, UserId: 1},
	}

	svc := services.NewBookmarkService(mockBRepo, mockTRepo, mockARepo)

	req := domain.AddBookmarkRequest{
		TargetType:       "Article",
		ExternalTargetId: 100,
		Note:             "  Ghi   chú   có    nhiều    khoảng  trắng  ",
	}
	res, err := svc.AddBookmark(context.Background(), 1, req)

	if err != nil {
		t.Fatalf("Expected no error, got %v", err)
	}
	expected := "Ghi chú có nhiều khoảng trắng"
	if res.Note != expected {
		t.Errorf("Expected normalized note %q, got %q", expected, res.Note)
	}
}

func TestAddBookmark_DuplicateActive(t *testing.T) {
	mockBRepo := &MockBookmarkRepo{
		getByAccTargetResult: &domain.Bookmark{
			BookmarkId:          5,
			EngagementTargetId:  10,
			EngagementAccountId: 20,
			RemovedAt:           nil, // active
		},
	}
	mockTRepo := &MockEngagementTargetRepo{
		getResult: &domain.EngagementTarget{EngagementTargetId: 10, TargetType: "Article", ExternalTargetId: 100},
	}
	mockARepo := &MockEngagementAccountRepo{
		getResult: &domain.EngagementAccount{EngagementAccountId: 20, UserId: 1},
	}

	svc := services.NewBookmarkService(mockBRepo, mockTRepo, mockARepo)

	req := domain.AddBookmarkRequest{TargetType: "Article", ExternalTargetId: 100, Note: "test"}
	_, err := svc.AddBookmark(context.Background(), 1, req)

	if !errors.Is(err, domain.ErrDuplicateBookmark) {
		t.Fatalf("Expected ErrDuplicateBookmark, got %v", err)
	}
}

func TestAddBookmark_ReactivateSoftDeleted(t *testing.T) {
	removedTime := time.Now().Add(-24 * time.Hour)
	mockBRepo := &MockBookmarkRepo{
		getByAccTargetResult: &domain.Bookmark{
			BookmarkId:          5,
			EngagementTargetId:  10,
			EngagementAccountId: 20,
			RemovedAt:           &removedTime, // soft deleted previously
		},
		restoreResult: &domain.Bookmark{
			BookmarkId:          5,
			EngagementTargetId:  10,
			EngagementAccountId: 20,
			CreatedAt:           time.Now(),
			RemovedAt:           nil,
		},
	}
	mockTRepo := &MockEngagementTargetRepo{
		getResult: &domain.EngagementTarget{EngagementTargetId: 10, TargetType: "Article", ExternalTargetId: 100},
	}
	mockARepo := &MockEngagementAccountRepo{
		getResult: &domain.EngagementAccount{EngagementAccountId: 20, UserId: 1},
	}

	svc := services.NewBookmarkService(mockBRepo, mockTRepo, mockARepo)

	req := domain.AddBookmarkRequest{TargetType: "Article", ExternalTargetId: 100, Note: "Reactivated note"}
	res, err := svc.AddBookmark(context.Background(), 1, req)

	if err != nil {
		t.Fatalf("Expected soft-deleted bookmark to reactivate successfully, got error: %v", err)
	}
	if res.BookmarkId != 5 {
		t.Errorf("Expected restored BookmarkId 5, got %d", res.BookmarkId)
	}
	if mockBRepo.lastRestoredBookmarkId != 5 {
		t.Errorf("Expected Restore to be called with ID 5, got %d", mockBRepo.lastRestoredBookmarkId)
	}
}

func TestAddBookmark_ValidationEdgeCases(t *testing.T) {
	tests := []struct {
		name       string
		userId     int64
		req        domain.AddBookmarkRequest
		wantErrMsg string
	}{
		{
			name:       "Invalid_ZeroUserId",
			userId:     0,
			req:        domain.AddBookmarkRequest{TargetType: "Article", ExternalTargetId: 100},
			wantErrMsg: "user_id must be a positive integer",
		},
		{
			name:       "Invalid_NegativeUserId",
			userId:     -1,
			req:        domain.AddBookmarkRequest{TargetType: "Article", ExternalTargetId: 100},
			wantErrMsg: "user_id must be a positive integer",
		},
		{
			name:       "Invalid_EmptyTargetType",
			userId:     1,
			req:        domain.AddBookmarkRequest{TargetType: "", ExternalTargetId: 100},
			wantErrMsg: "target_type cannot be null, empty",
		},
		{
			name:       "Invalid_WhitespaceTargetType",
			userId:     1,
			req:        domain.AddBookmarkRequest{TargetType: "   ", ExternalTargetId: 100},
			wantErrMsg: "target_type cannot be null, empty",
		},
		{
			name:       "Invalid_UnknownTargetType",
			userId:     1,
			req:        domain.AddBookmarkRequest{TargetType: "UnknownEntity", ExternalTargetId: 100},
			wantErrMsg: "target_type \"UnknownEntity\" is invalid",
		},
		{
			name:       "Invalid_TargetTypeSpecialCharacters",
			userId:     1,
			req:        domain.AddBookmarkRequest{TargetType: "Article@#$", ExternalTargetId: 100},
			wantErrMsg: "contains forbidden characters",
		},
		{
			name:       "Invalid_ZeroExternalTargetId",
			userId:     1,
			req:        domain.AddBookmarkRequest{TargetType: "Article", ExternalTargetId: 0},
			wantErrMsg: "external_target_id must be a positive integer",
		},
		{
			name:       "Invalid_NegativeExternalTargetId",
			userId:     1,
			req:        domain.AddBookmarkRequest{TargetType: "Article", ExternalTargetId: -99},
			wantErrMsg: "external_target_id must be a positive integer",
		},
		{
			name:       "Invalid_NoteTooLong_Over500Chars",
			userId:     1,
			req:        domain.AddBookmarkRequest{TargetType: "Article", ExternalTargetId: 100, Note: strings.Repeat("A", 501)},
			wantErrMsg: "note cannot exceed 500 characters",
		},
		{
			name:       "Invalid_NoteWithScriptTag",
			userId:     1,
			req:        domain.AddBookmarkRequest{TargetType: "Article", ExternalTargetId: 100, Note: "<script>alert('xss')</script>"},
			wantErrMsg: "HTML or XML tags",
		},
		{
			name:       "Invalid_NoteWithImgTag",
			userId:     1,
			req:        domain.AddBookmarkRequest{TargetType: "Article", ExternalTargetId: 100, Note: "Note with <img src=x onerror=alert(1)>"},
			wantErrMsg: "HTML or XML tags",
		},
		{
			name:       "Invalid_NoteWithJavascriptScheme",
			userId:     1,
			req:        domain.AddBookmarkRequest{TargetType: "Article", ExternalTargetId: 100, Note: "click javascript:alert(1)"},
			wantErrMsg: "unsafe script or XSS patterns",
		},
		{
			name:       "Invalid_NoteWithSqlDropTable",
			userId:     1,
			req:        domain.AddBookmarkRequest{TargetType: "Article", ExternalTargetId: 100, Note: "note'; DROP TABLE Bookmarks; --"},
			wantErrMsg: "unsafe SQL keywords",
		},
		{
			name:       "Invalid_NoteWithSqlUnionSelect",
			userId:     1,
			req:        domain.AddBookmarkRequest{TargetType: "Article", ExternalTargetId: 100, Note: "' UNION SELECT 1,2,3 --"},
			wantErrMsg: "unsafe SQL keywords",
		},
		{
			name:       "Invalid_NoteWithSqlOr1Equals1",
			userId:     1,
			req:        domain.AddBookmarkRequest{TargetType: "Article", ExternalTargetId: 100, Note: "test OR 1=1"},
			wantErrMsg: "unsafe SQL keywords",
		},
		{
			name:       "Invalid_NoteWithControlCharacter",
			userId:     1,
			req:        domain.AddBookmarkRequest{TargetType: "Article", ExternalTargetId: 100, Note: "test\x00note"},
			wantErrMsg: "unprintable control characters",
		},
	}

	for _, tc := range tests {
		t.Run(tc.name, func(t *testing.T) {
			svc := services.NewBookmarkService(&MockBookmarkRepo{}, &MockEngagementTargetRepo{}, &MockEngagementAccountRepo{})
			_, err := svc.AddBookmark(context.Background(), tc.userId, tc.req)
			if err == nil {
				t.Fatalf("Expected error containing %q, got nil", tc.wantErrMsg)
			}
			if !errors.Is(err, domain.ErrInvalidInput) {
				t.Errorf("Expected domain.ErrInvalidInput wrapped error, got: %v", err)
			}
			if !strings.Contains(err.Error(), tc.wantErrMsg) {
				t.Errorf("Expected error to contain %q, got %q", tc.wantErrMsg, err.Error())
			}
		})
	}
}

// ========================
// 2. REMOVE BOOKMARK TESTS
// ========================

func TestRemoveBookmark_Success(t *testing.T) {
	mockBRepo := &MockBookmarkRepo{}
	mockTRepo := &MockEngagementTargetRepo{}
	mockARepo := &MockEngagementAccountRepo{
		getResult: &domain.EngagementAccount{EngagementAccountId: 20, UserId: 1},
	}

	svc := services.NewBookmarkService(mockBRepo, mockTRepo, mockARepo)
	err := svc.RemoveBookmark(context.Background(), 1, 10)

	if err != nil {
		t.Fatalf("Expected no error, got %v", err)
	}
}

func TestRemoveBookmark_NotFound(t *testing.T) {
	mockBRepo := &MockBookmarkRepo{
		deleteError: domain.ErrNotFound,
	}
	mockTRepo := &MockEngagementTargetRepo{}
	mockARepo := &MockEngagementAccountRepo{
		getResult: &domain.EngagementAccount{EngagementAccountId: 20, UserId: 1},
	}

	svc := services.NewBookmarkService(mockBRepo, mockTRepo, mockARepo)
	err := svc.RemoveBookmark(context.Background(), 1, 999)

	if !errors.Is(err, domain.ErrNotFound) {
		t.Fatalf("Expected domain.ErrNotFound, got %v", err)
	}
}

func TestRemoveBookmark_AccountNotFound(t *testing.T) {
	mockBRepo := &MockBookmarkRepo{}
	mockTRepo := &MockEngagementTargetRepo{}
	mockARepo := &MockEngagementAccountRepo{
		getResult: nil, // Account doesn't exist
	}

	svc := services.NewBookmarkService(mockBRepo, mockTRepo, mockARepo)
	err := svc.RemoveBookmark(context.Background(), 1, 10)

	if !errors.Is(err, domain.ErrNotFound) {
		t.Fatalf("Expected domain.ErrNotFound when account not found, got %v", err)
	}
}

func TestRemoveBookmark_ValidationErrors(t *testing.T) {
	tests := []struct {
		name       string
		userId     int64
		bookmarkId int64
	}{
		{"Invalid_ZeroUserId", 0, 10},
		{"Invalid_NegativeUserId", -1, 10},
		{"Invalid_ZeroBookmarkId", 1, 0},
		{"Invalid_NegativeBookmarkId", 1, -5},
	}

	for _, tc := range tests {
		t.Run(tc.name, func(t *testing.T) {
			svc := services.NewBookmarkService(&MockBookmarkRepo{}, &MockEngagementTargetRepo{}, &MockEngagementAccountRepo{})
			err := svc.RemoveBookmark(context.Background(), tc.userId, tc.bookmarkId)
			if !errors.Is(err, domain.ErrInvalidInput) {
				t.Errorf("Expected domain.ErrInvalidInput, got %v", err)
			}
		})
	}
}

// ========================
// 3. VIEW BOOKMARKS LIST TESTS
// ========================

func TestViewBookmarksList_Success(t *testing.T) {
	target := &domain.EngagementTarget{TargetType: "Article", ExternalTargetId: 100}
	note := "Valid test note"
	mockBRepo := &MockBookmarkRepo{
		getByAccResult: []domain.Bookmark{
			{BookmarkId: 1, EngagementTargetId: 10, EngagementAccountId: 20, EngagementTarget: target, Note: &note, CreatedAt: time.Now()},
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
	if res[0].TargetType != "Article" || res[0].ExternalTargetId != 100 || res[0].Note != note {
		t.Errorf("Unexpected result: %+v", res[0])
	}
}

func TestViewBookmarksList_Empty(t *testing.T) {
	mockBRepo := &MockBookmarkRepo{
		getByAccResult: []domain.Bookmark{},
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
	if res == nil || len(res) != 0 {
		t.Errorf("Expected empty slice [], got %+v", res)
	}
}

func TestViewBookmarksList_AccountNotFound_ReturnsEmpty(t *testing.T) {
	mockBRepo := &MockBookmarkRepo{}
	mockTRepo := &MockEngagementTargetRepo{}
	mockARepo := &MockEngagementAccountRepo{
		getResult: nil,
	}

	svc := services.NewBookmarkService(mockBRepo, mockTRepo, mockARepo)
	res, err := svc.ViewBookmarksList(context.Background(), 1)

	if err != nil {
		t.Fatalf("Expected no error, got %v", err)
	}
	if res == nil || len(res) != 0 {
		t.Errorf("Expected empty slice [] for new account, got %+v", res)
	}
}

func TestViewBookmarksList_InvalidUserId(t *testing.T) {
	svc := services.NewBookmarkService(&MockBookmarkRepo{}, &MockEngagementTargetRepo{}, &MockEngagementAccountRepo{})
	_, err := svc.ViewBookmarksList(context.Background(), 0)
	if !errors.Is(err, domain.ErrInvalidInput) {
		t.Errorf("Expected domain.ErrInvalidInput for zero userId, got %v", err)
	}
}

// ========================
// 4. FILTER BOOKMARKS BY TYPE TESTS
// ========================

func TestFilterBookmarksByType_Success(t *testing.T) {
	target := &domain.EngagementTarget{TargetType: "StudyMaterial", ExternalTargetId: 200}
	mockBRepo := &MockBookmarkRepo{
		getByAccTypeResult: []domain.Bookmark{
			{BookmarkId: 2, EngagementTargetId: 15, EngagementAccountId: 20, EngagementTarget: target, CreatedAt: time.Now()},
		},
	}
	mockTRepo := &MockEngagementTargetRepo{}
	mockARepo := &MockEngagementAccountRepo{
		getResult: &domain.EngagementAccount{EngagementAccountId: 20, UserId: 1},
	}

	svc := services.NewBookmarkService(mockBRepo, mockTRepo, mockARepo)
	res, err := svc.FilterBookmarksByType(context.Background(), 1, "StudyMaterial")

	if err != nil {
		t.Fatalf("Expected no error, got %v", err)
	}
	if len(res) != 1 {
		t.Fatalf("Expected 1 result, got %v", len(res))
	}
	if res[0].TargetType != "StudyMaterial" || res[0].ExternalTargetId != 200 {
		t.Errorf("Unexpected result: %+v", res[0])
	}
}

func TestFilterBookmarksByType_EmptyResult(t *testing.T) {
	mockBRepo := &MockBookmarkRepo{
		getByAccTypeResult: []domain.Bookmark{},
	}
	mockTRepo := &MockEngagementTargetRepo{}
	mockARepo := &MockEngagementAccountRepo{
		getResult: &domain.EngagementAccount{EngagementAccountId: 20, UserId: 1},
	}

	svc := services.NewBookmarkService(mockBRepo, mockTRepo, mockARepo)
	res, err := svc.FilterBookmarksByType(context.Background(), 1, "Question")

	if err != nil {
		t.Fatalf("Expected no error, got %v", err)
	}
	if res == nil || len(res) != 0 {
		t.Errorf("Expected empty slice, got %+v", res)
	}
}

func TestFilterBookmarksByType_InvalidTypes(t *testing.T) {
	tests := []struct {
		name       string
		targetType string
	}{
		{"EmptyType", ""},
		{"WhitespaceType", "   "},
		{"UnknownType", "RandomEntity"},
		{"SqlInjectionType", "Article' OR 1=1 --"},
		{"XssType", "<script>alert(1)</script>"},
		{"SpecialCharsType", "Article@#$%"},
	}

	for _, tc := range tests {
		t.Run(tc.name, func(t *testing.T) {
			svc := services.NewBookmarkService(&MockBookmarkRepo{}, &MockEngagementTargetRepo{}, &MockEngagementAccountRepo{})
			_, err := svc.FilterBookmarksByType(context.Background(), 1, tc.targetType)
			if !errors.Is(err, domain.ErrInvalidInput) {
				t.Errorf("Expected domain.ErrInvalidInput for type %q, got %v", tc.targetType, err)
			}
		})
	}
}

func TestFilterBookmarksByType_InvalidUserId(t *testing.T) {
	svc := services.NewBookmarkService(&MockBookmarkRepo{}, &MockEngagementTargetRepo{}, &MockEngagementAccountRepo{})
	_, err := svc.FilterBookmarksByType(context.Background(), -1, "Article")
	if !errors.Is(err, domain.ErrInvalidInput) {
		t.Errorf("Expected domain.ErrInvalidInput for negative userId, got %v", err)
	}
}
