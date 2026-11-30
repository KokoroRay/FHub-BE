package handlers_test

import (
	"net/http"
	"net/http/httptest"
	"testing"

	"github.com/fhub/communication-service/internal/adapters/handlers"
	ws "github.com/fhub/communication-service/internal/adapters/websocket"
	"github.com/stretchr/testify/assert"
)

func TestSetupRouter_AndCORS(t *testing.T) {
	// Pass non-nil empty handler pointers so every route registration branch in SetupRouter executes
	router := handlers.SetupRouter(
		&handlers.CampaignHandler{},
		&handlers.DeliveryHandler{},
		&handlers.NotificationHandler{},
		&handlers.BlockHandler{},
		&handlers.ConversationHandler{},
		&handlers.MessageHandler{},
		nil,
	)

	// Health check with allowed origin
	req := httptest.NewRequest(http.MethodGet, "/health", nil)
	req.Header.Set("Origin", "https://fhub.com.vn")
	rr := httptest.NewRecorder()
	router.ServeHTTP(rr, req)
	assert.Equal(t, http.StatusOK, rr.Code)
	assert.Equal(t, "https://fhub.com.vn", rr.Header().Get("Access-Control-Allow-Origin"))

	// Subdomain wildcard + OPTIONS preflight
	req = httptest.NewRequest(http.MethodOptions, "/api/communication/notifications", nil)
	req.Header.Set("Origin", "https://dev.fhub.com.vn")
	rr = httptest.NewRecorder()
	router.ServeHTTP(rr, req)
	assert.Equal(t, http.StatusOK, rr.Code)

	// Realtime stats route with explicit wsHandler
	h := ws.NewHandler(ws.NewHub())
	router2 := handlers.SetupRouter(nil, nil, nil, nil, nil, nil, h)
	req = httptest.NewRequest(http.MethodGet, "/api/communication/realtime/stats", nil)
	rr = httptest.NewRecorder()
	router2.ServeHTTP(rr, req)
	assert.Equal(t, http.StatusOK, rr.Code)
}
