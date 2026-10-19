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
	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/internal/core/services"
)

// mockMessageService giả lập ports.IMessageService
type mockMessageService struct {
	sendMessageFn   func(ctx context.Context, userID int64, conversationId int64, req ports.SendMessageRequest) (*domain.Message, error)
	listMessagesFn  func(ctx context.Context, userID int64, conversationId int64, pageNumber, pageSize int) (*ports.MessageListResult, error)
	deleteMessageFn func(ctx context.Context, userID int64, conversationId int64, messageId int64) error
}

func (m *mockMessageService) SendMessage(ctx context.Context, userID int64, conversationId int64, req ports.SendMessageRequest) (*domain.Message, error) {
	if m.sendMessageFn != nil {
		return m.sendMessageFn(ctx, userID, conversationId, req)
	}
	return &domain.Message{MessageId: 1, ConversationId: conversationId, SentAt: time.Now()}, nil
}

func (m *mockMessageService) ListMessages(ctx context.Context, userID int64, conversationId int64, pageNumber, pageSize int) (*ports.MessageListResult, error) {
	if m.listMessagesFn != nil {
		return m.listMessagesFn(ctx, userID, conversationId, pageNumber, pageSize)
	}
	return &ports.MessageListResult{Items: []*ports.MessageItem{}, TotalCount: 0}, nil
}

func (m *mockMessageService) DeleteMessage(ctx context.Context, userID int64, conversationId int64, messageId int64) error {
	if m.deleteMessageFn != nil {
		return m.deleteMessageFn(ctx, userID, conversationId, messageId)
	}
	return nil
}

// ─────────────────────────────────────────────────────────────────────────────
// Tests for MessageHandler
// ─────────────────────────────────────────────────────────────────────────────

func TestMessageHandler_SendMessage(t *testing.T) {
	svc := &mockMessageService{
		sendMessageFn: func(ctx context.Context, userID int64, conversationId int64, req ports.SendMessageRequest) (*domain.Message, error) {
			if conversationId == 403 {
				return nil, services.ErrNotParticipant
			}
			if conversationId == 404 {
				return nil, services.ErrConversationNotFound
			}
			if conversationId == 405 {
				return nil, services.ErrUserBlocked
			}
			return &domain.Message{
				MessageId:       1,
				ConversationId:  conversationId,
				Body:            req.Body,
				MessageType:     req.MessageType,
				SentAt:          time.Now(),
			}, nil
		},
	}
	h := handlers.NewMessageHandler(svc)

	t.Run("Missing Auth Header", func(t *testing.T) {
		body := bytes.NewBufferString(`{"body": "Hi"}`)
		req := httptest.NewRequest("POST", "/api/communication/conversations/1/messages", body)
		req.SetPathValue("id", "1")
		w := httptest.NewRecorder()
		h.SendMessage(w, req)
		if w.Code != http.StatusUnauthorized {
			t.Errorf("expected 401, got %d", w.Code)
		}
	})

	t.Run("Invalid conversation ID", func(t *testing.T) {
		body := bytes.NewBufferString(`{"body": "Hi"}`)
		req := httptest.NewRequest("POST", "/api/communication/conversations/abc/messages", body)
		req.SetPathValue("id", "abc")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.SendMessage(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400, got %d", w.Code)
		}
	})

	t.Run("Empty body and attachment -> 400", func(t *testing.T) {
		body := bytes.NewBufferString(`{}`)
		req := httptest.NewRequest("POST", "/api/communication/conversations/1/messages", body)
		req.SetPathValue("id", "1")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.SendMessage(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400, got %d", w.Code)
		}
	})

	t.Run("Not Participant -> 403", func(t *testing.T) {
		body := bytes.NewBufferString(`{"body": "Hello"}`)
		req := httptest.NewRequest("POST", "/api/communication/conversations/403/messages", body)
		req.SetPathValue("id", "403")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.SendMessage(w, req)
		if w.Code != http.StatusForbidden {
			t.Errorf("expected 403, got %d", w.Code)
		}
	})

	t.Run("User Blocked -> 403", func(t *testing.T) {
		body := bytes.NewBufferString(`{"body": "Hello"}`)
		req := httptest.NewRequest("POST", "/api/communication/conversations/405/messages", body)
		req.SetPathValue("id", "405")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.SendMessage(w, req)
		if w.Code != http.StatusForbidden {
			t.Errorf("expected 403, got %d", w.Code)
		}
	})

	t.Run("Conversation Not Found -> 404", func(t *testing.T) {
		body := bytes.NewBufferString(`{"body": "Hello"}`)
		req := httptest.NewRequest("POST", "/api/communication/conversations/404/messages", body)
		req.SetPathValue("id", "404")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.SendMessage(w, req)
		if w.Code != http.StatusNotFound {
			t.Errorf("expected 404, got %d", w.Code)
		}
	})

	t.Run("Success -> 201", func(t *testing.T) {
		body := bytes.NewBufferString(`{"body": "Hello there"}`)
		req := httptest.NewRequest("POST", "/api/communication/conversations/1/messages", body)
		req.SetPathValue("id", "1")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.SendMessage(w, req)
		if w.Code != http.StatusCreated {
			t.Errorf("expected 201, got %d", w.Code)
		}
	})
}

func TestMessageHandler_ListMessages(t *testing.T) {
	svc := &mockMessageService{
		listMessagesFn: func(ctx context.Context, userID int64, conversationId int64, pageNumber, pageSize int) (*ports.MessageListResult, error) {
			if conversationId == 403 {
				return nil, services.ErrNotParticipant
			}
			return &ports.MessageListResult{
				Items: []*ports.MessageItem{
					{MessageId: 1, ConversationId: conversationId, Status: "SENT"},
				},
				TotalCount: 1,
				PageNumber: pageNumber,
				PageSize:   pageSize,
			}, nil
		},
	}
	h := handlers.NewMessageHandler(svc)

	t.Run("Missing Auth Header", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/communication/conversations/1/messages", nil)
		req.SetPathValue("id", "1")
		w := httptest.NewRecorder()
		h.ListMessages(w, req)
		if w.Code != http.StatusUnauthorized {
			t.Errorf("expected 401, got %d", w.Code)
		}
	})

	t.Run("Invalid page", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/communication/conversations/1/messages?page=0", nil)
		req.SetPathValue("id", "1")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.ListMessages(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400, got %d", w.Code)
		}
	})

	t.Run("Not participant -> 403", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/communication/conversations/403/messages", nil)
		req.SetPathValue("id", "403")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.ListMessages(w, req)
		if w.Code != http.StatusForbidden {
			t.Errorf("expected 403, got %d", w.Code)
		}
	})

	t.Run("Success -> 200", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/communication/conversations/1/messages?page=1&page_size=20", nil)
		req.SetPathValue("id", "1")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.ListMessages(w, req)
		if w.Code != http.StatusOK {
			t.Errorf("expected 200, got %d", w.Code)
		}
	})
}

func TestMessageHandler_DeleteMessage(t *testing.T) {
	svc := &mockMessageService{
		deleteMessageFn: func(ctx context.Context, userID int64, conversationId int64, messageId int64) error {
			if messageId == 403 {
				return services.ErrUnauthorizedDelete
			}
			if messageId == 404 {
				return services.ErrMessageNotFound
			}
			return nil
		},
	}
	h := handlers.NewMessageHandler(svc)

	t.Run("Missing Auth Header", func(t *testing.T) {
		req := httptest.NewRequest("DELETE", "/api/communication/conversations/1/messages/1", nil)
		req.SetPathValue("id", "1")
		req.SetPathValue("messageId", "1")
		w := httptest.NewRecorder()
		h.DeleteMessage(w, req)
		if w.Code != http.StatusUnauthorized {
			t.Errorf("expected 401, got %d", w.Code)
		}
	})

	t.Run("Invalid message ID", func(t *testing.T) {
		req := httptest.NewRequest("DELETE", "/api/communication/conversations/1/messages/abc", nil)
		req.SetPathValue("id", "1")
		req.SetPathValue("messageId", "abc")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.DeleteMessage(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400, got %d", w.Code)
		}
	})

	t.Run("Unauthorized delete -> 403", func(t *testing.T) {
		req := httptest.NewRequest("DELETE", "/api/communication/conversations/1/messages/403", nil)
		req.SetPathValue("id", "1")
		req.SetPathValue("messageId", "403")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.DeleteMessage(w, req)
		if w.Code != http.StatusForbidden {
			t.Errorf("expected 403, got %d", w.Code)
		}
	})

	t.Run("Message not found -> 404", func(t *testing.T) {
		req := httptest.NewRequest("DELETE", "/api/communication/conversations/1/messages/404", nil)
		req.SetPathValue("id", "1")
		req.SetPathValue("messageId", "404")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.DeleteMessage(w, req)
		if w.Code != http.StatusNotFound {
			t.Errorf("expected 404, got %d", w.Code)
		}
	})

	t.Run("Success -> 200", func(t *testing.T) {
		req := httptest.NewRequest("DELETE", "/api/communication/conversations/1/messages/1", nil)
		req.SetPathValue("id", "1")
		req.SetPathValue("messageId", "1")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.DeleteMessage(w, req)
		if w.Code != http.StatusOK {
			t.Errorf("expected 200, got %d", w.Code)
		}
		var resp map[string]string
		_ = json.NewDecoder(w.Body).Decode(&resp)
		if resp["message"] != "Message deleted successfully." {
			t.Errorf("unexpected message response: %v", resp)
		}
	})
}
