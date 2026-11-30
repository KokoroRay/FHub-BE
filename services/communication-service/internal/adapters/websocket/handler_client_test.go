package websocket

import (
	"bytes"
	"crypto/hmac"
	"crypto/sha256"
	"encoding/base64"
	"encoding/json"
	"net/http"
	"net/http/httptest"
	"strings"
	"testing"
	"time"

	"github.com/gorilla/websocket"
	"github.com/stretchr/testify/assert"
	"github.com/stretchr/testify/require"
)

func makeTestJWT(secret string, sub string, role string) string {
	header := base64.RawURLEncoding.EncodeToString([]byte(`{"alg":"HS256","typ":"JWT"}`))
	payloadBytes, _ := json.Marshal(map[string]interface{}{
		"sub":  sub,
		"role": role,
		"exp":  time.Now().Add(time.Hour).Unix(),
	})
	payload := base64.RawURLEncoding.EncodeToString(payloadBytes)
	signingInput := header + "." + payload
	mac := hmac.New(sha256.New, []byte(secret))
	mac.Write([]byte(signingInput))
	sig := base64.RawURLEncoding.EncodeToString(mac.Sum(nil))
	return signingInput + "." + sig
}

func TestHandler_BroadcastInternalEventAndStats(t *testing.T) {
	hub := NewHub()
	go hub.Run()
	h := NewHandler(hub)

	// Method Not Allowed
	rr := httptest.NewRecorder()
	h.BroadcastInternalEvent(rr, httptest.NewRequest(http.MethodGet, "/api/communication/internal/events", nil))
	assert.Equal(t, http.StatusMethodNotAllowed, rr.Code)

	// Bad JSON
	rr = httptest.NewRecorder()
	h.BroadcastInternalEvent(rr, httptest.NewRequest(http.MethodPost, "/api/communication/internal/events", bytes.NewBufferString("{bad")))
	assert.Equal(t, http.StatusBadRequest, rr.Code)

	// Scopes: USER, ROLE, BROADCAST, default
	for _, body := range []string{
		`{"type":"CHAT","scope":"USER","targetId":10,"payload":{"msg":"hi"}}`,
		`{"type":"NOTICE","scope":"ROLE","role":"Student","payload":{"msg":"hi"}}`,
		`{"type":"SYS","scope":"BROADCAST","payload":{"msg":"all"}}`,
		`{"type":"SYS","scope":"UNKNOWN","payload":{"msg":"fallback"}}`,
	} {
		rr = httptest.NewRecorder()
		h.BroadcastInternalEvent(rr, httptest.NewRequest(http.MethodPost, "/api/communication/internal/events", bytes.NewBufferString(body)))
		assert.Equal(t, http.StatusOK, rr.Code)
	}

	// GetRealtimeStats
	rr = httptest.NewRecorder()
	h.GetRealtimeStats(rr, httptest.NewRequest(http.MethodGet, "/api/communication/realtime/stats", nil))
	assert.Equal(t, http.StatusOK, rr.Code)
	assert.Contains(t, rr.Body.String(), `"operational"`)
}

func TestHandler_ServeWS_AndClientPumps(t *testing.T) {
	secret := "test-jwt-secret-key-for-ws-1234567890"
	t.Setenv("JWT_SECRET", secret)

	hub := NewHub()
	go hub.Run()
	h := NewHandler(hub)

	// Unauthorized (no token)
	rr := httptest.NewRecorder()
	h.ServeWS(rr, httptest.NewRequest(http.MethodGet, "/api/communication/ws", nil))
	assert.Equal(t, http.StatusUnauthorized, rr.Code)

	// Valid token over live httptest WebSocket server
	srv := httptest.NewServer(http.HandlerFunc(h.ServeWS))
	defer srv.Close()

	token := makeTestJWT(secret, "55", "Student")
	wsURL := "ws" + strings.TrimPrefix(srv.URL, "http") + "?token=" + token
	conn, resp, err := websocket.DefaultDialer.Dial(wsURL, nil)
	require.NoError(t, err)
	require.Equal(t, http.StatusSwitchingProtocols, resp.StatusCode)

	// Receive SYSTEM_CONNECTED welcome event from writePump
	_ = conn.SetReadDeadline(time.Now().Add(2 * time.Second))
	_, msg, err := conn.ReadMessage()
	require.NoError(t, err)
	assert.Contains(t, string(msg), "SYSTEM_CONNECTED")

	// Send HEARTBEAT_PING -> expect HEARTBEAT_PONG from readPump/writePump
	require.NoError(t, conn.WriteJSON(ClientMessage{Type: EventHeartbeatPing}))
	_, pongMsg, err := conn.ReadMessage()
	require.NoError(t, err)
	assert.Contains(t, string(pongMsg), EventHeartbeatPong)

	// Send CHAT_TYPING to self (user 55) -> expect forwarded typing event
	require.NoError(t, conn.WriteJSON(ClientMessage{Type: EventChatTyping, ConversationID: 9, RecipientID: 55}))
	_, typingMsg, err := conn.ReadMessage()
	require.NoError(t, err)
	assert.Contains(t, string(typingMsg), EventChatTyping)

	// Exercise Client.String() and Hub helpers
	c := &Client{UserID: 55, Role: "Student"}
	assert.Equal(t, "Client[User:55, Role:Student]", c.String())

	_ = conn.Close()
	time.Sleep(50 * time.Millisecond)
}
