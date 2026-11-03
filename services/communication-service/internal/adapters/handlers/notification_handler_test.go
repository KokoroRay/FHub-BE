package handlers_test

import (
	"context"
	"errors"
	"net/http"
	"net/http/httptest"
	"testing"
	"time"

	"github.com/fhub/communication-service/internal/adapters/handlers"
	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/internal/core/services"
)

type mockNotificationService struct {
	getNotificationsFn         func(ctx context.Context, userID int64, filter ports.NotificationFilter) (*ports.NotificationListResult, error)
	markNotificationReadFn     func(ctx context.Context, userID int64, notificationID int64) error
	markAllNotificationsReadFn func(ctx context.Context, userID int64) (int64, error)
	deleteNotificationFn       func(ctx context.Context, userID int64, notificationID int64) error
	createNotificationFn func(ctx context.Context, req ports.CreateNotificationRequest) (*domain.Notification, error)
}

func (m *mockNotificationService) GetNotifications(ctx context.Context, userID int64, filter ports.NotificationFilter) (*ports.NotificationListResult, error) {
	if m.getNotificationsFn != nil {
		return m.getNotificationsFn(ctx, userID, filter)
	}
	return &ports.NotificationListResult{Items: []*domain.Notification{}, TotalCount: 0, UnreadCount: 0}, nil
}

func (m *mockNotificationService) MarkNotificationRead(ctx context.Context, userID int64, notificationID int64) error {
	if m.markNotificationReadFn != nil {
		return m.markNotificationReadFn(ctx, userID, notificationID)
	}
	return nil
}

func (m *mockNotificationService) MarkAllNotificationsRead(ctx context.Context, userID int64) (int64, error) {
	if m.markAllNotificationsReadFn != nil {
		return m.markAllNotificationsReadFn(ctx, userID)
	}
	return 0, nil
}


func (m *mockNotificationService) CreateNotification(ctx context.Context, req ports.CreateNotificationRequest) (*domain.Notification, error) {
	if m.createNotificationFn != nil {
		return m.createNotificationFn(ctx, req)
	}
	return &domain.Notification{}, nil
}

func (m *mockNotificationService) DeleteNotification(ctx context.Context, userID int64, notificationID int64) error {
	if m.deleteNotificationFn != nil {
		return m.deleteNotificationFn(ctx, userID, notificationID)
	}
	return nil
}

// ─────────────────────────────────────────────────────────────────────────────
// Tests for NotificationHandler
// ─────────────────────────────────────────────────────────────────────────────

func TestNotificationHandler_ListNotifications(t *testing.T) {
	t.Run("Unauthorized - missing header", func(t *testing.T) {
		h := handlers.NewNotificationHandler(&mockNotificationService{})
		req := httptest.NewRequest(http.MethodGet, "/api/communication/notifications", nil)
		rec := httptest.NewRecorder()

		h.ListNotifications(rec, req)
		if rec.Code != http.StatusUnauthorized {
			t.Errorf("expected status 401, got %d", rec.Code)
		}
	})

	t.Run("Invalid is_read parameter", func(t *testing.T) {
		h := handlers.NewNotificationHandler(&mockNotificationService{})
		req := httptest.NewRequest(http.MethodGet, "/api/communication/notifications?is_read=invalid", nil)
		req.Header.Set("X-User-Id", "42")
		rec := httptest.NewRecorder()

		h.ListNotifications(rec, req)
		if rec.Code != http.StatusBadRequest {
			t.Errorf("expected status 400, got %d", rec.Code)
		}
	})

	t.Run("Invalid page parameter", func(t *testing.T) {
		h := handlers.NewNotificationHandler(&mockNotificationService{})
		req := httptest.NewRequest(http.MethodGet, "/api/communication/notifications?page=0", nil)
		req.Header.Set("X-User-Id", "42")
		rec := httptest.NewRecorder()

		h.ListNotifications(rec, req)
		if rec.Code != http.StatusBadRequest {
			t.Errorf("expected status 400, got %d", rec.Code)
		}
	})

	t.Run("Invalid page_size parameter", func(t *testing.T) {
		h := handlers.NewNotificationHandler(&mockNotificationService{})
		req := httptest.NewRequest(http.MethodGet, "/api/communication/notifications?page_size=101", nil)
		req.Header.Set("X-User-Id", "42")
		rec := httptest.NewRecorder()

		h.ListNotifications(rec, req)
		if rec.Code != http.StatusBadRequest {
			t.Errorf("expected status 400, got %d", rec.Code)
		}
	})

	t.Run("AccountNotFound error", func(t *testing.T) {
		svc := &mockNotificationService{
			getNotificationsFn: func(ctx context.Context, userID int64, filter ports.NotificationFilter) (*ports.NotificationListResult, error) {
				return nil, services.ErrAccountNotFound
			},
		}
		h := handlers.NewNotificationHandler(svc)
		req := httptest.NewRequest(http.MethodGet, "/api/communication/notifications", nil)
		req.Header.Set("X-User-Id", "42")
		rec := httptest.NewRecorder()

		h.ListNotifications(rec, req)
		if rec.Code != http.StatusNotFound {
			t.Errorf("expected status 404, got %d", rec.Code)
		}
	})

	t.Run("Success with filters", func(t *testing.T) {
		svc := &mockNotificationService{
			getNotificationsFn: func(ctx context.Context, userID int64, filter ports.NotificationFilter) (*ports.NotificationListResult, error) {
				return &ports.NotificationListResult{
					Items: []*domain.Notification{
						{NotificationId: 1, Title: "Test", Body: "Body", CreatedAt: time.Now()},
					},
					TotalCount:  1,
					UnreadCount: 1,
					PageNumber:  1,
					PageSize:    10,
				}, nil
			},
		}
		h := handlers.NewNotificationHandler(svc)
		req := httptest.NewRequest(http.MethodGet, "/api/communication/notifications?is_read=false&page=1&page_size=10&type=SYSTEM", nil)
		req.Header.Set("X-User-Id", "42")
		rec := httptest.NewRecorder()

		h.ListNotifications(rec, req)
		if rec.Code != http.StatusOK {
			t.Errorf("expected status 200, got %d", rec.Code)
		}
	})
}

func TestNotificationHandler_MarkOneAsRead(t *testing.T) {
	t.Run("Unauthorized - missing header", func(t *testing.T) {
		h := handlers.NewNotificationHandler(&mockNotificationService{})
		req := httptest.NewRequest(http.MethodPatch, "/api/communication/notifications/1/read", nil)
		rec := httptest.NewRecorder()

		h.MarkOneAsRead(rec, req)
		if rec.Code != http.StatusUnauthorized {
			t.Errorf("expected status 401, got %d", rec.Code)
		}
	})

	t.Run("Invalid notification id", func(t *testing.T) {
		h := handlers.NewNotificationHandler(&mockNotificationService{})
		req := httptest.NewRequest(http.MethodPatch, "/api/communication/notifications/abc/read", nil)
		req.SetPathValue("id", "abc")
		req.Header.Set("X-User-Id", "42")
		rec := httptest.NewRecorder()

		h.MarkOneAsRead(rec, req)
		if rec.Code != http.StatusBadRequest {
			t.Errorf("expected status 400, got %d", rec.Code)
		}
	})

	t.Run("Notification not found", func(t *testing.T) {
		svc := &mockNotificationService{
			markNotificationReadFn: func(ctx context.Context, userID, notificationID int64) error {
				return services.ErrNotificationNotFound
			},
		}
		h := handlers.NewNotificationHandler(svc)
		req := httptest.NewRequest(http.MethodPatch, "/api/communication/notifications/99/read", nil)
		req.SetPathValue("id", "99")
		req.Header.Set("X-User-Id", "42")
		rec := httptest.NewRecorder()

		h.MarkOneAsRead(rec, req)
		if rec.Code != http.StatusNotFound {
			t.Errorf("expected status 404, got %d", rec.Code)
		}
	})

	t.Run("Success", func(t *testing.T) {
		svc := &mockNotificationService{
			markNotificationReadFn: func(ctx context.Context, userID, notificationID int64) error {
				return nil
			},
		}
		h := handlers.NewNotificationHandler(svc)
		req := httptest.NewRequest(http.MethodPatch, "/api/communication/notifications/1/read", nil)
		req.SetPathValue("id", "1")
		req.Header.Set("X-User-Id", "42")
		rec := httptest.NewRecorder()

		h.MarkOneAsRead(rec, req)
		if rec.Code != http.StatusOK {
			t.Errorf("expected status 200, got %d", rec.Code)
		}
	})
}

func TestNotificationHandler_MarkAllAsRead(t *testing.T) {
	t.Run("Unauthorized - missing header", func(t *testing.T) {
		h := handlers.NewNotificationHandler(&mockNotificationService{})
		req := httptest.NewRequest(http.MethodPatch, "/api/communication/notifications/read-all", nil)
		rec := httptest.NewRecorder()

		h.MarkAllAsRead(rec, req)
		if rec.Code != http.StatusUnauthorized {
			t.Errorf("expected status 401, got %d", rec.Code)
		}
	})

	t.Run("Service error", func(t *testing.T) {
		svc := &mockNotificationService{
			markAllNotificationsReadFn: func(ctx context.Context, userID int64) (int64, error) {
				return 0, errors.New("db error")
			},
		}
		h := handlers.NewNotificationHandler(svc)
		req := httptest.NewRequest(http.MethodPatch, "/api/communication/notifications/read-all", nil)
		req.Header.Set("X-User-Id", "42")
		rec := httptest.NewRecorder()

		h.MarkAllAsRead(rec, req)
		if rec.Code != http.StatusInternalServerError {
			t.Errorf("expected status 500, got %d", rec.Code)
		}
	})

	t.Run("Success", func(t *testing.T) {
		svc := &mockNotificationService{
			markAllNotificationsReadFn: func(ctx context.Context, userID int64) (int64, error) {
				return 3, nil
			},
		}
		h := handlers.NewNotificationHandler(svc)
		req := httptest.NewRequest(http.MethodPatch, "/api/communication/notifications/read-all", nil)
		req.Header.Set("X-User-Id", "42")
		rec := httptest.NewRecorder()

		h.MarkAllAsRead(rec, req)
		if rec.Code != http.StatusOK {
			t.Errorf("expected status 200, got %d", rec.Code)
		}
	})
}

func TestNotificationHandler_DeleteNotification(t *testing.T) {
	t.Run("Unauthorized - missing header", func(t *testing.T) {
		h := handlers.NewNotificationHandler(&mockNotificationService{})
		req := httptest.NewRequest(http.MethodDelete, "/api/communication/notifications/1", nil)
		rec := httptest.NewRecorder()

		h.DeleteNotification(rec, req)
		if rec.Code != http.StatusUnauthorized {
			t.Errorf("expected status 401, got %d", rec.Code)
		}
	})

	t.Run("Invalid notification id", func(t *testing.T) {
		h := handlers.NewNotificationHandler(&mockNotificationService{})
		req := httptest.NewRequest(http.MethodDelete, "/api/communication/notifications/0", nil)
		req.SetPathValue("id", "0")
		req.Header.Set("X-User-Id", "42")
		rec := httptest.NewRecorder()

		h.DeleteNotification(rec, req)
		if rec.Code != http.StatusBadRequest {
			t.Errorf("expected status 400, got %d", rec.Code)
		}
	})

	t.Run("Mandatory notification error -> 403", func(t *testing.T) {
		svc := &mockNotificationService{
			deleteNotificationFn: func(ctx context.Context, userID, notificationID int64) error {
				return services.ErrMandatoryNotification
			},
		}
		h := handlers.NewNotificationHandler(svc)
		req := httptest.NewRequest(http.MethodDelete, "/api/communication/notifications/1", nil)
		req.SetPathValue("id", "1")
		req.Header.Set("X-User-Id", "42")
		rec := httptest.NewRecorder()

		h.DeleteNotification(rec, req)
		if rec.Code != http.StatusForbidden {
			t.Errorf("expected status 403, got %d", rec.Code)
		}
	})

	t.Run("Success -> 204", func(t *testing.T) {
		svc := &mockNotificationService{
			deleteNotificationFn: func(ctx context.Context, userID, notificationID int64) error {
				return nil
			},
		}
		h := handlers.NewNotificationHandler(svc)
		req := httptest.NewRequest(http.MethodDelete, "/api/communication/notifications/1", nil)
		req.SetPathValue("id", "1")
		req.Header.Set("X-User-Id", "42")
		rec := httptest.NewRecorder()

		h.DeleteNotification(rec, req)
		if rec.Code != http.StatusNoContent {
			t.Errorf("expected status 204, got %d", rec.Code)
		}
	})
}
