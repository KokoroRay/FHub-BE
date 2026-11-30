package handlers_test

import (
	"bytes"
	"context"
	"errors"
	"net/http"
	"net/http/httptest"
	"testing"

	"github.com/fhub/communication-service/internal/adapters/handlers"
	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/stretchr/testify/assert"
)

func TestConversationAndNotificationHandlers_ExtraCoverage(t *testing.T) {
	// ConversationHandler: DeleteConversation & ClearAllConversations
	cSvc := &mockConversationService{}
	ch := handlers.NewConversationHandler(cSvc)

	// DeleteConversation: unauthorized, invalid id, service error, success
	req := httptest.NewRequest(http.MethodDelete, "/api/communication/conversations/5", nil)
	req.SetPathValue("id", "5")
	rr := httptest.NewRecorder()
	ch.DeleteConversation(rr, req)
	assert.Equal(t, http.StatusUnauthorized, rr.Code)

	req.Header.Set("X-User-Id", "10")
	req.SetPathValue("id", "bad")
	rr = httptest.NewRecorder()
	ch.DeleteConversation(rr, req)
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	req.SetPathValue("id", "5")
	cSvc.deleteConversationFn = func(ctx context.Context, userID, conversationId int64) error { return errors.New("db") }
	rr = httptest.NewRecorder()
	ch.DeleteConversation(rr, req)
	assert.Equal(t, http.StatusInternalServerError, rr.Code)

	cSvc.deleteConversationFn = func(ctx context.Context, userID, conversationId int64) error { return nil }
	rr = httptest.NewRecorder()
	ch.DeleteConversation(rr, req)
	assert.Equal(t, http.StatusOK, rr.Code)

	// ClearAllConversations: unauthorized, service error, success
	req = httptest.NewRequest(http.MethodDelete, "/api/communication/conversations", nil)
	rr = httptest.NewRecorder()
	ch.ClearAllConversations(rr, req)
	assert.Equal(t, http.StatusUnauthorized, rr.Code)

	req.Header.Set("X-User-Id", "10")
	cSvc.clearAllConversationsFn = func(ctx context.Context, userID int64) error { return errors.New("db") }
	rr = httptest.NewRecorder()
	ch.ClearAllConversations(rr, req)
	assert.Equal(t, http.StatusInternalServerError, rr.Code)

	cSvc.clearAllConversationsFn = func(ctx context.Context, userID int64) error { return nil }
	rr = httptest.NewRecorder()
	ch.ClearAllConversations(rr, req)
	assert.Equal(t, http.StatusOK, rr.Code)

	// NotificationHandler: CreateNotification
	nSvc := &mockNotificationService{}
	nh := handlers.NewNotificationHandler(nSvc)

	rr = httptest.NewRecorder()
	nh.CreateNotification(rr, httptest.NewRequest(http.MethodPost, "/api/communication/notifications", bytes.NewBufferString("{bad")))
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	rr = httptest.NewRecorder()
	nh.CreateNotification(rr, httptest.NewRequest(http.MethodPost, "/api/communication/notifications", bytes.NewBufferString(`{"recipient_user_id":0,"title":"t","message":"m"}`)))
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	rr = httptest.NewRecorder()
	nh.CreateNotification(rr, httptest.NewRequest(http.MethodPost, "/api/communication/notifications", bytes.NewBufferString(`{"recipient_user_id":5,"title":"","message":"m"}`)))
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	nSvc.createNotificationFn = func(ctx context.Context, req ports.CreateNotificationRequest) (*domain.Notification, error) {
		return nil, errors.New("db")
	}
	rr = httptest.NewRecorder()
	nh.CreateNotification(rr, httptest.NewRequest(http.MethodPost, "/api/communication/notifications", bytes.NewBufferString(`{"recipient_user_id":5,"title":"Hi","message":"Body"}`)))
	assert.Equal(t, http.StatusInternalServerError, rr.Code)

	nSvc.createNotificationFn = func(ctx context.Context, req ports.CreateNotificationRequest) (*domain.Notification, error) {
		return &domain.Notification{NotificationId: 99, Title: req.Title, Body: req.Message}, nil
	}
	rr = httptest.NewRecorder()
	nh.CreateNotification(rr, httptest.NewRequest(http.MethodPost, "/api/communication/notifications", bytes.NewBufferString(`{"recipient_user_id":5,"title":"Hi","message":"Body"}`)))
	assert.Equal(t, http.StatusCreated, rr.Code)
}
