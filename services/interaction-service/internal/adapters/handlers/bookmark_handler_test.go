package handlers_test

import (
	"bytes"
	"context"
	"encoding/json"
	"net/http"
	"net/http/httptest"
	"testing"
	"time"

	"github.com/fhub/interaction-service/internal/adapters/handlers"
	"github.com/fhub/interaction-service/internal/core/domain"
)

// MockBookmarkService implements ports.IBookmarkService for HTTP handler unit tests
type MockBookmarkService struct {
	addBookmarkResult     *domain.BookmarkResponse
	addBookmarkErr        error
	removeBookmarkErr     error
	viewBookmarksResult   []domain.BookmarkResponse
	viewBookmarksErr      error
	filterBookmarksResult []domain.BookmarkResponse
	filterBookmarksErr    error
}

func (m *MockBookmarkService) AddBookmark(ctx context.Context, userId int64, req domain.AddBookmarkRequest) (*domain.BookmarkResponse, error) {
	if m.addBookmarkErr != nil {
		return nil, m.addBookmarkErr
	}
	if m.addBookmarkResult != nil {
		return m.addBookmarkResult, nil
	}
	return &domain.BookmarkResponse{
		BookmarkId:          1,
		EngagementTargetId:  10,
		EngagementAccountId: 20,
		TargetType:          req.TargetType,
		ExternalTargetId:    req.ExternalTargetId,
		Note:                req.Note,
		CreatedAt:           time.Now(),
	}, nil
}

func (m *MockBookmarkService) RemoveBookmark(ctx context.Context, userId int64, bookmarkId int64) error {
	return m.removeBookmarkErr
}

func (m *MockBookmarkService) ViewBookmarksList(ctx context.Context, userId int64) ([]domain.BookmarkResponse, error) {
	if m.viewBookmarksErr != nil {
		return nil, m.viewBookmarksErr
	}
	if m.viewBookmarksResult != nil {
		return m.viewBookmarksResult, nil
	}
	return []domain.BookmarkResponse{}, nil
}

func (m *MockBookmarkService) FilterBookmarksByType(ctx context.Context, userId int64, targetType string) ([]domain.BookmarkResponse, error) {
	if m.filterBookmarksErr != nil {
		return nil, m.filterBookmarksErr
	}
	if m.filterBookmarksResult != nil {
		return m.filterBookmarksResult, nil
	}
	return []domain.BookmarkResponse{}, nil
}

func TestBookmarkHandler_AddBookmark(t *testing.T) {
	t.Run("Success_Returns201Created", func(t *testing.T) {
		mockSvc := &MockBookmarkService{}
		handler := handlers.NewBookmarkHandler(mockSvc)

		body, _ := json.Marshal(domain.AddBookmarkRequest{
			TargetType:       "Article",
			ExternalTargetId: 100,
			Note:             "Useful software design article",
		})
		req := httptest.NewRequest("POST", "/api/bookmarks", bytes.NewReader(body))
		req.Header.Set("Content-Type", "application/json")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()

		handler.AddBookmark(w, req)
		if w.Code != http.StatusCreated {
			t.Fatalf("expected 201 Created, got %d. Body: %s", w.Code, w.Body.String())
		}
	})

	t.Run("MissingUserIdHeader_Returns401", func(t *testing.T) {
		mockSvc := &MockBookmarkService{}
		handler := handlers.NewBookmarkHandler(mockSvc)

		body, _ := json.Marshal(domain.AddBookmarkRequest{
			TargetType:       "Article",
			ExternalTargetId: 100,
		})
		req := httptest.NewRequest("POST", "/api/bookmarks", bytes.NewReader(body))
		w := httptest.NewRecorder()

		handler.AddBookmark(w, req)
		if w.Code != http.StatusUnauthorized {
			t.Fatalf("expected 401 Unauthorized, got %d", w.Code)
		}
	})

	t.Run("InvalidUserIdHeader_Returns401", func(t *testing.T) {
		mockSvc := &MockBookmarkService{}
		handler := handlers.NewBookmarkHandler(mockSvc)

		body, _ := json.Marshal(domain.AddBookmarkRequest{
			TargetType:       "Article",
			ExternalTargetId: 100,
		})
		req := httptest.NewRequest("POST", "/api/bookmarks", bytes.NewReader(body))
		req.Header.Set("X-User-Id", "-99")
		w := httptest.NewRecorder()

		handler.AddBookmark(w, req)
		if w.Code != http.StatusUnauthorized {
			t.Fatalf("expected 401 Unauthorized for negative userId, got %d", w.Code)
		}
	})

	t.Run("MalformedJSON_Returns400", func(t *testing.T) {
		mockSvc := &MockBookmarkService{}
		handler := handlers.NewBookmarkHandler(mockSvc)

		req := httptest.NewRequest("POST", "/api/bookmarks", bytes.NewReader([]byte("{invalid-json")))
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()

		handler.AddBookmark(w, req)
		if w.Code != http.StatusBadRequest {
			t.Fatalf("expected 400 Bad Request, got %d", w.Code)
		}
	})

	t.Run("DuplicateBookmark_Returns409Conflict", func(t *testing.T) {
		mockSvc := &MockBookmarkService{
			addBookmarkErr: domain.ErrDuplicateBookmark,
		}
		handler := handlers.NewBookmarkHandler(mockSvc)

		body, _ := json.Marshal(domain.AddBookmarkRequest{
			TargetType:       "Article",
			ExternalTargetId: 100,
		})
		req := httptest.NewRequest("POST", "/api/bookmarks", bytes.NewReader(body))
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()

		handler.AddBookmark(w, req)
		if w.Code != http.StatusConflict {
			t.Fatalf("expected 409 Conflict, got %d", w.Code)
		}
	})

	t.Run("ValidationError_Returns400BadRequest", func(t *testing.T) {
		mockSvc := &MockBookmarkService{
			addBookmarkErr: domain.ErrInvalidInput,
		}
		handler := handlers.NewBookmarkHandler(mockSvc)

		body, _ := json.Marshal(domain.AddBookmarkRequest{
			TargetType:       "UnknownType",
			ExternalTargetId: 100,
		})
		req := httptest.NewRequest("POST", "/api/bookmarks", bytes.NewReader(body))
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()

		handler.AddBookmark(w, req)
		if w.Code != http.StatusBadRequest {
			t.Fatalf("expected 400 Bad Request, got %d", w.Code)
		}
	})
}

func TestBookmarkHandler_RemoveBookmark(t *testing.T) {
	t.Run("Success_Returns200OK", func(t *testing.T) {
		mockSvc := &MockBookmarkService{}
		handler := handlers.NewBookmarkHandler(mockSvc)

		req := httptest.NewRequest("DELETE", "/api/bookmarks/10", nil)
		req.SetPathValue("id", "10")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()

		handler.RemoveBookmark(w, req)
		if w.Code != http.StatusOK {
			t.Fatalf("expected 200 OK, got %d", w.Code)
		}
	})

	t.Run("MissingUserIdHeader_Returns401", func(t *testing.T) {
		mockSvc := &MockBookmarkService{}
		handler := handlers.NewBookmarkHandler(mockSvc)

		req := httptest.NewRequest("DELETE", "/api/bookmarks/10", nil)
		req.SetPathValue("id", "10")
		w := httptest.NewRecorder()

		handler.RemoveBookmark(w, req)
		if w.Code != http.StatusUnauthorized {
			t.Fatalf("expected 401 Unauthorized, got %d", w.Code)
		}
	})

	t.Run("InvalidBookmarkId_Returns400", func(t *testing.T) {
		mockSvc := &MockBookmarkService{}
		handler := handlers.NewBookmarkHandler(mockSvc)

		req := httptest.NewRequest("DELETE", "/api/bookmarks/abc", nil)
		req.SetPathValue("id", "abc")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()

		handler.RemoveBookmark(w, req)
		if w.Code != http.StatusBadRequest {
			t.Fatalf("expected 400 Bad Request, got %d", w.Code)
		}
	})

	t.Run("ZeroBookmarkId_Returns400", func(t *testing.T) {
		mockSvc := &MockBookmarkService{}
		handler := handlers.NewBookmarkHandler(mockSvc)

		req := httptest.NewRequest("DELETE", "/api/bookmarks/0", nil)
		req.SetPathValue("id", "0")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()

		handler.RemoveBookmark(w, req)
		if w.Code != http.StatusBadRequest {
			t.Fatalf("expected 400 Bad Request, got %d", w.Code)
		}
	})

	t.Run("NotFound_Returns404", func(t *testing.T) {
		mockSvc := &MockBookmarkService{
			removeBookmarkErr: domain.ErrNotFound,
		}
		handler := handlers.NewBookmarkHandler(mockSvc)

		req := httptest.NewRequest("DELETE", "/api/bookmarks/999", nil)
		req.SetPathValue("id", "999")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()

		handler.RemoveBookmark(w, req)
		if w.Code != http.StatusNotFound {
			t.Fatalf("expected 404 Not Found, got %d", w.Code)
		}
	})
}

func TestBookmarkHandler_ViewBookmarksList(t *testing.T) {
	t.Run("Success_Returns200WithList", func(t *testing.T) {
		mockSvc := &MockBookmarkService{
			viewBookmarksResult: []domain.BookmarkResponse{
				{BookmarkId: 1, TargetType: "Article", ExternalTargetId: 100, Note: "test"},
			},
		}
		handler := handlers.NewBookmarkHandler(mockSvc)

		req := httptest.NewRequest("GET", "/api/bookmarks", nil)
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()

		handler.ViewOrFilterBookmarks(w, req)
		if w.Code != http.StatusOK {
			t.Fatalf("expected 200 OK, got %d", w.Code)
		}

		var resp []domain.BookmarkResponse
		if err := json.Unmarshal(w.Body.Bytes(), &resp); err != nil {
			t.Fatalf("failed to decode response: %v", err)
		}
		if len(resp) != 1 {
			t.Fatalf("expected 1 item, got %d", len(resp))
		}
	})

	t.Run("MissingUserIdHeader_Returns401", func(t *testing.T) {
		mockSvc := &MockBookmarkService{}
		handler := handlers.NewBookmarkHandler(mockSvc)

		req := httptest.NewRequest("GET", "/api/bookmarks", nil)
		w := httptest.NewRecorder()

		handler.ViewOrFilterBookmarks(w, req)
		if w.Code != http.StatusUnauthorized {
			t.Fatalf("expected 401 Unauthorized, got %d", w.Code)
		}
	})
}

func TestBookmarkHandler_FilterBookmarks(t *testing.T) {
	t.Run("Success_Returns200WithFilteredList", func(t *testing.T) {
		mockSvc := &MockBookmarkService{
			filterBookmarksResult: []domain.BookmarkResponse{
				{BookmarkId: 2, TargetType: "StudyMaterial", ExternalTargetId: 200},
			},
		}
		handler := handlers.NewBookmarkHandler(mockSvc)

		req := httptest.NewRequest("GET", "/api/bookmarks/filter?type=StudyMaterial", nil)
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()

		handler.ViewOrFilterBookmarks(w, req)
		if w.Code != http.StatusOK {
			t.Fatalf("expected 200 OK, got %d", w.Code)
		}

		var resp []domain.BookmarkResponse
		if err := json.Unmarshal(w.Body.Bytes(), &resp); err != nil {
			t.Fatalf("failed to decode response: %v", err)
		}
		if len(resp) != 1 {
			t.Fatalf("expected 1 item, got %d", len(resp))
		}
	})

	t.Run("Filter_MissingType_Returns400", func(t *testing.T) {
		mockSvc := &MockBookmarkService{}
		handler := handlers.NewBookmarkHandler(mockSvc)

		req := httptest.NewRequest("GET", "/api/bookmarks/filter", nil)
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()

		handler.ViewOrFilterBookmarks(w, req)
		if w.Code != http.StatusBadRequest {
			t.Fatalf("expected 400 Bad Request when 'type' param missing, got %d", w.Code)
		}
	})

	t.Run("Filter_InvalidType_Returns400", func(t *testing.T) {
		mockSvc := &MockBookmarkService{
			filterBookmarksErr: domain.ErrInvalidInput,
		}
		handler := handlers.NewBookmarkHandler(mockSvc)

		req := httptest.NewRequest("GET", "/api/bookmarks/filter?type=InvalidType", nil)
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()

		handler.ViewOrFilterBookmarks(w, req)
		if w.Code != http.StatusBadRequest {
			t.Fatalf("expected 400 Bad Request for invalid type, got %d", w.Code)
		}
	})
}

