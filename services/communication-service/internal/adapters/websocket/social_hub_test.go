package websocket

import (
	"bytes"
	"encoding/json"
	"net/http"
	"net/http/httptest"
	"testing"
	"time"
)

func TestHub_RoomsAndPresence(t *testing.T) {
	hub := NewHub()
	go hub.Run()

	c1 := &Client{Hub: hub, Send: make(chan []byte, 16), UserID: 101, Role: "Student"}
	c2 := &Client{Hub: hub, Send: make(chan []byte, 16), UserID: 202, Role: "Student"}

	hub.register <- c1
	hub.register <- c2
	time.Sleep(20 * time.Millisecond)

	// Kiểm tra GetOnlineUserIDs
	onlineMap := hub.GetOnlineUserIDs([]int64{101, 202, 999})
	if !onlineMap[101] || !onlineMap[202] || onlineMap[999] {
		t.Fatalf("unexpected onlineMap: %+v", onlineMap)
	}

	// Đăng ký room
	room := "post:QUESTION:55"
	hub.SubscribeRoom(c1, room)
	hub.SubscribeRoom(c2, room)

	// Broadcast loại trừ user 101 -> chỉ c2 nhận
	hub.BroadcastToRoom(room, NewEvent(EventPostTyping, map[string]interface{}{"userId": 101}), 101)

	select {
	case msg := <-c2.Send:
		var evt Event
		if err := json.Unmarshal(msg, &evt); err != nil || evt.Type != EventPostTyping {
			t.Fatalf("unexpected event for c2: %s", string(msg))
		}
	case <-time.After(100 * time.Millisecond):
		t.Fatal("c2 did not receive room broadcast")
	}

	select {
	case msg := <-c1.Send:
		t.Fatalf("c1 should be excluded from room broadcast, got: %s", string(msg))
	default:
	}

	// Huỷ đăng ký c2 và kiểm tra không còn nhận
	hub.UnsubscribeRoom(c2, room)
	hub.BroadcastToRoom(room, NewEvent(EventPostLiveUpdate, map[string]interface{}{"id": 1}), 0)

	select {
	case msg := <-c2.Send:
		t.Fatalf("c2 should not receive after unsubscribe, got: %s", string(msg))
	default:
	}

	select {
	case <-c1.Send:
	case <-time.After(100 * time.Millisecond):
		t.Fatal("c1 should still receive room broadcast")
	}
}

func TestHandler_CheckPresence(t *testing.T) {
	hub := NewHub()
	go hub.Run()

	c1 := &Client{Hub: hub, Send: make(chan []byte, 16), UserID: 77, Role: "Student"}
	hub.register <- c1
	time.Sleep(20 * time.Millisecond)

	h := NewHandler(hub)
	body := bytes.NewBufferString(`{"userIds":[77, 88]}`)
	req := httptest.NewRequest(http.MethodPost, "/api/communication/presence/check", body)
	rec := httptest.NewRecorder()

	h.CheckPresence(rec, req)

	if rec.Code != http.StatusOK {
		t.Fatalf("expected 200, got %d", rec.Code)
	}

	var resp struct {
		OnlineMap map[string]bool `json:"onlineMap"`
	}
	if err := json.Unmarshal(rec.Body.Bytes(), &resp); err != nil {
		t.Fatalf("failed to decode response: %v", err)
	}
	if !resp.OnlineMap["77"] || resp.OnlineMap["88"] {
		t.Fatalf("unexpected presence response: %+v", resp.OnlineMap)
	}
}
