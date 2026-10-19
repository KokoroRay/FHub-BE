package handlers_test

import (
	"bytes"
	"context"
	"encoding/json"
	"net/http"
	"net/http/httptest"
	"strings"
	"testing"
	"time"

	"github.com/fhub/communication-service/internal/adapters/handlers"
	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/internal/core/services"
)

// mockBlockService giả lập ports.IBlockService cho Handler test
type mockBlockService struct {
	listBlockedUsersFn       func(ctx context.Context, userID int64, pageNumber, pageSize int) (*ports.BlockedUserListResult, error)
	blockUserFn              func(ctx context.Context, userID int64, req ports.BlockUserRequest) (*domain.UserBlock, error)
	unblockUserFn            func(ctx context.Context, userID int64, targetID int64) error
	isBlockedBidirectionalFn func(ctx context.Context, accountId1, accountId2 int64) (bool, error)
}

func (m *mockBlockService) ListBlockedUsers(ctx context.Context, userID int64, pageNumber, pageSize int) (*ports.BlockedUserListResult, error) {
	if m.listBlockedUsersFn != nil {
		return m.listBlockedUsersFn(ctx, userID, pageNumber, pageSize)
	}
	return &ports.BlockedUserListResult{Items: []*ports.BlockedUserItem{}, TotalCount: 0}, nil
}

func (m *mockBlockService) BlockUser(ctx context.Context, userID int64, req ports.BlockUserRequest) (*domain.UserBlock, error) {
	if m.blockUserFn != nil {
		return m.blockUserFn(ctx, userID, req)
	}
	return &domain.UserBlock{UserBlockId: 1, BlockerAccountId: 10, BlockedAccountId: 20}, nil
}

func (m *mockBlockService) UnblockUser(ctx context.Context, userID int64, targetID int64) error {
	if m.unblockUserFn != nil {
		return m.unblockUserFn(ctx, userID, targetID)
	}
	return nil
}

func (m *mockBlockService) IsBlockedBidirectional(ctx context.Context, accountId1, accountId2 int64) (bool, error) {
	if m.isBlockedBidirectionalFn != nil {
		return m.isBlockedBidirectionalFn(ctx, accountId1, accountId2)
	}
	return false, nil
}

// ─────────────────────────────────────────────────────────────────────────────
// Tests for BlockHandler
// ─────────────────────────────────────────────────────────────────────────────

func TestBlockHandler_ListBlockedUsers(t *testing.T) {
	svc := &mockBlockService{
		listBlockedUsersFn: func(ctx context.Context, userID int64, pageNumber, pageSize int) (*ports.BlockedUserListResult, error) {
			return &ports.BlockedUserListResult{
				Items: []*ports.BlockedUserItem{
					{UserBlockId: 1, BlockerAccountId: 10, BlockedAccountId: 20, CreatedAt: time.Now()},
				},
				TotalCount: 1,
				PageNumber: pageNumber,
				PageSize:   pageSize,
			}, nil
		},
	}
	h := handlers.NewBlockHandler(svc)

	t.Run("Unauthorized - missing header", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/communication/blocks", nil)
		w := httptest.NewRecorder()
		h.ListBlockedUsers(w, req)
		if w.Code != http.StatusUnauthorized {
			t.Errorf("expected 401, got %d", w.Code)
		}
	})

	t.Run("Invalid page parameter", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/communication/blocks?page=abc", nil)
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.ListBlockedUsers(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400, got %d", w.Code)
		}
	})

	t.Run("Invalid page_size parameter", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/communication/blocks?page_size=200", nil)
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.ListBlockedUsers(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400, got %d", w.Code)
		}
	})

	t.Run("Success", func(t *testing.T) {
		req := httptest.NewRequest("GET", "/api/communication/blocks?page=1&page_size=10", nil)
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.ListBlockedUsers(w, req)
		if w.Code != http.StatusOK {
			t.Errorf("expected 200, got %d", w.Code)
		}
	})
}

func TestBlockHandler_BlockUser(t *testing.T) {
	svc := &mockBlockService{
		blockUserFn: func(ctx context.Context, userID int64, req ports.BlockUserRequest) (*domain.UserBlock, error) {
			if req.TargetAccountId != nil && *req.TargetAccountId == 10 {
				return nil, services.ErrCannotBlockSelf
			}
			if req.TargetAccountId != nil && *req.TargetAccountId == 999 {
				return nil, services.ErrTargetNotFound
			}
			if req.TargetAccountId != nil && *req.TargetAccountId == 30 {
				return nil, services.ErrAlreadyBlocked
			}
			return &domain.UserBlock{
				UserBlockId:      1,
				BlockerAccountId: 10,
				BlockedAccountId: *req.TargetAccountId,
			}, nil
		},
	}
	h := handlers.NewBlockHandler(svc)

	t.Run("Missing Auth Header", func(t *testing.T) {
		body := bytes.NewBufferString(`{"target_account_id": 20}`)
		req := httptest.NewRequest("POST", "/api/communication/blocks", body)
		w := httptest.NewRecorder()
		h.BlockUser(w, req)
		if w.Code != http.StatusUnauthorized {
			t.Errorf("expected 401, got %d", w.Code)
		}
	})

	t.Run("Invalid JSON", func(t *testing.T) {
		body := bytes.NewBufferString(`invalid json`)
		req := httptest.NewRequest("POST", "/api/communication/blocks", body)
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.BlockUser(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400, got %d", w.Code)
		}
	})

	t.Run("Missing targets", func(t *testing.T) {
		body := bytes.NewBufferString(`{"reason": "spam"}`)
		req := httptest.NewRequest("POST", "/api/communication/blocks", body)
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.BlockUser(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400, got %d", w.Code)
		}
	})

	t.Run("Reason too long (>500 chars)", func(t *testing.T) {
		longReason := strings.Repeat("a", 501)
		payload, _ := json.Marshal(map[string]interface{}{
			"target_account_id": 20,
			"reason":            longReason,
		})
		req := httptest.NewRequest("POST", "/api/communication/blocks", bytes.NewBuffer(payload))
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.BlockUser(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400, got %d", w.Code)
		}
	})

	t.Run("Cannot block self -> 400", func(t *testing.T) {
		payload, _ := json.Marshal(map[string]interface{}{"target_account_id": 10})
		req := httptest.NewRequest("POST", "/api/communication/blocks", bytes.NewBuffer(payload))
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.BlockUser(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400, got %d", w.Code)
		}
	})

	t.Run("Already blocked -> 409", func(t *testing.T) {
		payload, _ := json.Marshal(map[string]interface{}{"target_account_id": 30})
		req := httptest.NewRequest("POST", "/api/communication/blocks", bytes.NewBuffer(payload))
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.BlockUser(w, req)
		if w.Code != http.StatusConflict {
			t.Errorf("expected 409, got %d", w.Code)
		}
	})

	t.Run("Target not found -> 404", func(t *testing.T) {
		payload, _ := json.Marshal(map[string]interface{}{"target_account_id": 999})
		req := httptest.NewRequest("POST", "/api/communication/blocks", bytes.NewBuffer(payload))
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.BlockUser(w, req)
		if w.Code != http.StatusNotFound {
			t.Errorf("expected 404, got %d", w.Code)
		}
	})

	t.Run("Success -> 201", func(t *testing.T) {
		payload, _ := json.Marshal(map[string]interface{}{"target_account_id": 20, "reason": "Spam"})
		req := httptest.NewRequest("POST", "/api/communication/blocks", bytes.NewBuffer(payload))
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.BlockUser(w, req)
		if w.Code != http.StatusCreated {
			t.Errorf("expected 201, got %d", w.Code)
		}
	})
}

func TestBlockHandler_UnblockUser(t *testing.T) {
	svc := &mockBlockService{
		unblockUserFn: func(ctx context.Context, userID int64, targetID int64) error {
			if targetID == 999 {
				return services.ErrBlockNotFound
			}
			return nil
		},
	}
	h := handlers.NewBlockHandler(svc)

	t.Run("Missing Auth Header", func(t *testing.T) {
		req := httptest.NewRequest("DELETE", "/api/communication/blocks/20", nil)
		req.SetPathValue("id", "20")
		w := httptest.NewRecorder()
		h.UnblockUser(w, req)
		if w.Code != http.StatusUnauthorized {
			t.Errorf("expected 401, got %d", w.Code)
		}
	})

	t.Run("Invalid ID", func(t *testing.T) {
		req := httptest.NewRequest("DELETE", "/api/communication/blocks/invalid", nil)
		req.SetPathValue("id", "invalid")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.UnblockUser(w, req)
		if w.Code != http.StatusBadRequest {
			t.Errorf("expected 400, got %d", w.Code)
		}
	})

	t.Run("Not found -> 404", func(t *testing.T) {
		req := httptest.NewRequest("DELETE", "/api/communication/blocks/999", nil)
		req.SetPathValue("id", "999")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.UnblockUser(w, req)
		if w.Code != http.StatusNotFound {
			t.Errorf("expected 404, got %d", w.Code)
		}
	})

	t.Run("Success -> 200", func(t *testing.T) {
		req := httptest.NewRequest("DELETE", "/api/communication/blocks/20", nil)
		req.SetPathValue("id", "20")
		req.Header.Set("X-User-Id", "1")
		w := httptest.NewRecorder()
		h.UnblockUser(w, req)
		if w.Code != http.StatusOK {
			t.Errorf("expected 200, got %d", w.Code)
		}
	})
}
