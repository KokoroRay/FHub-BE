package handlers_test

import (
	"bytes"
	"context"
	"encoding/json"
	"net/http"
	"net/http/httptest"
	"testing"
	"time"

	"github.com/fhub/communication-service/internal/adapters/handlers"
	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/internal/core/services"
)

// mockConversationService giả lập ports.IConversationService
type mockConversationService struct {
	createConversationFn    func(ctx context.Context, userID int64, req ports.CreateConversationRequest) (*ports.ConversationDetailResult, error)
	listConversationsFn     func(ctx context.Context, userID int64, pageNumber, pageSize int) (*ports.ConversationListResult, error)
	getConversationDetailFn func(ctx context.Context, userID int64, conversationId int64) (*ports.ConversationDetailResult, error)
	deleteConversationFn    func(ctx context.Context, userID int64, conversationId int64) error
	clearAllConversationsFn func(ctx context.Context, userID int64) error
}

func (m *mockConversationService) CreateConversation(ctx context.Context, userID int64, req ports.CreateConversationRequest) (*ports.ConversationDetailResult, error) {
	if m.createConversationFn != nil {
		return m.createConversationFn(ctx, userID, req)
	}
	return &ports.ConversationDetailResult{ConversationId: 1, ConversationType: "DIRECT"}, nil
}

func (m *mockConversationService) ListConversations(ctx context.Context, userID int64, pageNumber, pageSize int) (*ports.ConversationListResult, error) {
	if m.listConversationsFn != nil {
		return m.listConversationsFn(ctx, userID, pageNumber, pageSize)
	}
	return &ports.ConversationListResult{Items: []*ports.ConversationSummaryItem{}, TotalCount: 0}, nil
}

func (m *mockConversationService) GetConversationDetail(ctx context.Context, userID int64, conversationId int64) (*ports.ConversationDetailResult, error) {
	if m.getConversationDetailFn != nil {
		return m.getConversationDetailFn(ctx, userID, conversationId)
	}
	return &ports.ConversationDetailResult{ConversationId: conversationId, ConversationType: "DIRECT"}, nil
}

func (m *mockConversationService) DeleteConversation(ctx context.Context, userID int64, conversationId int64) error {
	if m.deleteConversationFn != nil {
		return m.deleteConversationFn(ctx, userID, conversationId)
	}
	return nil
}

func (m *mockConversationService) ClearAllConversations(ctx context.Context, userID int64) error {
	if m.clearAllConversationsFn != nil {
		return m.clearAllConversationsFn(ctx, userID)
	}
	return nil
}

// ─────────────────────────────────────────────────────────────────────────────
// Tests for ConversationHandler
// ─────────────────────────────────────────────────────────────────────────────

func TestConversationHandler_CreateConversation(t *testing.T) {
	svc := &mockConversationService{
		createConversationFn: func(ctx context.Context, userID int64, req ports.CreateConversationRequest) (*ports.ConversationDetailResult, error) {
			if req.TargetAccountId != nil && *req.TargetAccountId == 10 {
				return nil, services.ErrCannotMessageSelf
			}
			if req.TargetAccountId != nil && *req.TargetAccountId == 20 {
				return nil, services.ErrUserBlocked
			}
			if req.TargetAccountId != nil && *req.TargetAccountId == 30 {
				return nil, services.ErrDirectMessageDisabled
			}
			if req.TargetAccountId != nil && *req.TargetAccountId == 999 {
				return nil, services.ErrTargetNotFound
			}
			return &ports.ConversationDetailResult{
				ConversationId:   1,
				ConversationType: "DIRECT",
				CreatedAt:        time.Now(),
			}, nil
		},
	}
	h := handlers.NewConversationHandler(svc)

	t.Run("Missing Auth Header", func(t *testing.T) {
		body := bytes.NewBufferString(`{"target_account_id": 100}`)
		req := httptest.NewRequest("POST", "/api/communication/conversations", body)
		w := httptest.NewRecorder()
		h.CreateConversation(w, req)
		if w.Code != http.StatusUnauthorized {
			t.Errorf("expected 401, got %d", w.Code)
		}
	})

	t.Run("Invalid JSON", func(t *testing.T) {
		body := bytes.NewBufferString(`invalid`)
		req := httptest.NewRequest("POST", "/api/communication/conversations", body)
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.CreateConversation(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400, got %d", w.Code)
		}
	})

	t.Run("Missing targets", func(t *testing.T) {
		body := bytes.NewBufferString(`{}`)
		req := httptest.NewRequest("POST", "/api/communication/conversations", body)
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.CreateConversation(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400, got %d", w.Code)
		}
	})

	t.Run("Cannot message self -> 400", func(t *testing.T) {
		targetAcc := int64(10)
		body, _ := json.Marshal(ports.CreateConversationRequest{TargetAccountId: &targetAcc})
		req := httptest.NewRequest("POST", "/api/communication/conversations", bytes.NewBuffer(body))
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.CreateConversation(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400, got %d", w.Code)
		}
	})

	t.Run("User blocked -> 403", func(t *testing.T) {
		targetAcc := int64(20)
		body, _ := json.Marshal(ports.CreateConversationRequest{TargetAccountId: &targetAcc})
		req := httptest.NewRequest("POST", "/api/communication/conversations", bytes.NewBuffer(body))
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.CreateConversation(w, req)
		if w.Code != http.StatusForbidden {
			t.Errorf("expected 403, got %d", w.Code)
		}
	})

	t.Run("DM disabled -> 403", func(t *testing.T) {
		targetAcc := int64(30)
		body, _ := json.Marshal(ports.CreateConversationRequest{TargetAccountId: &targetAcc})
		req := httptest.NewRequest("POST", "/api/communication/conversations", bytes.NewBuffer(body))
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.CreateConversation(w, req)
		if w.Code != http.StatusForbidden {
			t.Errorf("expected 403, got %d", w.Code)
		}
	})

	t.Run("Target not found -> 404", func(t *testing.T) {
		targetAcc := int64(999)
		body, _ := json.Marshal(ports.CreateConversationRequest{TargetAccountId: &targetAcc})
		req := httptest.NewRequest("POST", "/api/communication/conversations", bytes.NewBuffer(body))
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.CreateConversation(w, req)
		if w.Code != http.StatusNotFound {
			t.Errorf("expected 404, got %d", w.Code)
		}
	})

	t.Run("Success -> 201", func(t *testing.T) {
		targetAcc := int64(100)
		body, _ := json.Marshal(ports.CreateConversationRequest{TargetAccountId: &targetAcc})
		req := httptest.NewRequest("POST", "/api/communication/conversations", bytes.NewBuffer(body))
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.CreateConversation(w, req)
		if w.Code != http.StatusCreated {
			t.Errorf("expected 201, got %d", w.Code)
		}
	})
}

func TestConversationHandler_ListConversations(t *testing.T) {
	svc := &mockConversationService{
		listConversationsFn: func(ctx context.Context, userID int64, pageNumber, pageSize int) (*ports.ConversationListResult, error) {
			return &ports.ConversationListResult{
				Items: []*ports.ConversationSummaryItem{
					{ConversationId: 1, ConversationType: "DIRECT"},
				},
				TotalCount: 1,
				PageNumber: pageNumber,
				PageSize:   pageSize,
			}, nil
		},
	}
	h := handlers.NewConversationHandler(svc)

	t.Run("Missing Auth Header", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/communication/conversations", nil)
		w := httptest.NewRecorder()
		h.ListConversations(w, req)
		if w.Code != http.StatusUnauthorized {
			t.Errorf("expected 401, got %d", w.Code)
		}
	})

	t.Run("Invalid page", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/communication/conversations?page=0", nil)
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.ListConversations(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400, got %d", w.Code)
		}
	})

	t.Run("Success -> 200", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/communication/conversations?page=1&page_size=20", nil)
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.ListConversations(w, req)
		if w.Code != http.StatusOK {
			t.Errorf("expected 200, got %d", w.Code)
		}
	})
}

func TestConversationHandler_GetConversationDetail(t *testing.T) {
	svc := &mockConversationService{
		getConversationDetailFn: func(ctx context.Context, userID int64, conversationId int64) (*ports.ConversationDetailResult, error) {
			if conversationId == 403 {
				return nil, services.ErrNotParticipant
			}
			if conversationId == 404 {
				return nil, services.ErrConversationNotFound
			}
			return &ports.ConversationDetailResult{
				ConversationId:   conversationId,
				ConversationType: "DIRECT",
			}, nil
		},
	}
	h := handlers.NewConversationHandler(svc)

	t.Run("Missing Auth Header", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/communication/conversations/1", nil)
		req.SetPathValue("id", "1")
		w := httptest.NewRecorder()
		h.GetConversationDetail(w, req)
		if w.Code != http.StatusUnauthorized {
			t.Errorf("expected 401, got %d", w.Code)
		}
	})

	t.Run("Invalid ID", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/communication/conversations/invalid", nil)
		req.SetPathValue("id", "invalid")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.GetConversationDetail(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400, got %d", w.Code)
		}
	})

	t.Run("Not Participant -> 403", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/communication/conversations/403", nil)
		req.SetPathValue("id", "403")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.GetConversationDetail(w, req)
		if w.Code != http.StatusForbidden {
			t.Errorf("expected 403, got %d", w.Code)
		}
	})

	t.Run("Not Found -> 404", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/communication/conversations/404", nil)
		req.SetPathValue("id", "404")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.GetConversationDetail(w, req)
		if w.Code != http.StatusNotFound {
			t.Errorf("expected 404, got %d", w.Code)
		}
	})

	t.Run("Success -> 200", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/communication/conversations/1", nil)
		req.SetPathValue("id", "1")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.GetConversationDetail(w, req)
		if w.Code != http.StatusOK {
			t.Errorf("expected 200, got %d", w.Code)
		}
	})
}
