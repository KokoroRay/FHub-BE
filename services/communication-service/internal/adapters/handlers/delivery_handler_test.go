package handlers_test

import (
	"context"
	"errors"
	"net/http"
	"net/http/httptest"
	"testing"

	"github.com/fhub/communication-service/internal/adapters/handlers"
)

type mockDeliveryService struct {
	processFn func(ctx context.Context, batchSize int) (int, error)
}

func (m *mockDeliveryService) ProcessPendingDeliveries(ctx context.Context, batchSize int) (int, error) {
	if m.processFn != nil {
		return m.processFn(ctx, batchSize)
	}
	return 0, nil
}

func TestDeliveryHandler_ProcessDeliveries(t *testing.T) {
	t.Run("Success with default batch size", func(t *testing.T) {
		svc := &mockDeliveryService{
			processFn: func(ctx context.Context, batchSize int) (int, error) {
				if batchSize != 100 {
					t.Errorf("expected default batchSize 100, got %d", batchSize)
				}
				return 42, nil
			},
		}
		h := handlers.NewDeliveryHandler(svc)
		req := httptest.NewRequest(http.MethodPost, "/api/communication/deliveries/process", nil)
		rec := httptest.NewRecorder()

		h.ProcessDeliveries(rec, req)

		if rec.Code != http.StatusOK {
			t.Errorf("expected status 200, got %d", rec.Code)
		}
	})

	t.Run("Success with custom batch size", func(t *testing.T) {
		svc := &mockDeliveryService{
			processFn: func(ctx context.Context, batchSize int) (int, error) {
				if batchSize != 50 {
					t.Errorf("expected batchSize 50, got %d", batchSize)
				}
				return 10, nil
			},
		}
		h := handlers.NewDeliveryHandler(svc)
		req := httptest.NewRequest(http.MethodPost, "/api/communication/deliveries/process?batchSize=50", nil)
		rec := httptest.NewRecorder()

		h.ProcessDeliveries(rec, req)

		if rec.Code != http.StatusOK {
			t.Errorf("expected status 200, got %d", rec.Code)
		}
	})

	t.Run("Service error returns 500", func(t *testing.T) {
		svc := &mockDeliveryService{
			processFn: func(ctx context.Context, batchSize int) (int, error) {
				return 0, errors.New("db connection failure")
			},
		}
		h := handlers.NewDeliveryHandler(svc)
		req := httptest.NewRequest(http.MethodPost, "/api/communication/deliveries/process", nil)
		rec := httptest.NewRecorder()

		h.ProcessDeliveries(rec, req)

		if rec.Code != http.StatusInternalServerError {
			t.Errorf("expected status 500, got %d", rec.Code)
		}
	})
}
