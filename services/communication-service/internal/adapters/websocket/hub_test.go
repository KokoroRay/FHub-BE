package websocket

import (
	"testing"
	"time"
)

func TestHub_RegisterAndBroadcast(t *testing.T) {
	hub := NewHub()
	go hub.Run()

	c1 := &Client{
		Hub:    hub,
		Send:   make(chan []byte, 10),
		UserID: 100,
		Role:   "Student",
	}

	c2 := &Client{
		Hub:    hub,
		Send:   make(chan []byte, 10),
		UserID: 200,
		Role:   "Community Moderator",
	}

	c3 := &Client{
		Hub:    hub,
		Send:   make(chan []byte, 10),
		UserID: 300,
		Role:   "Admin",
	}

	hub.register <- c1
	hub.register <- c2
	hub.register <- c3
	time.Sleep(20 * time.Millisecond)

	if count := hub.GetOnlineCount(); count != 3 {
		t.Errorf("expected online count 3, got %d", count)
	}

	if count := hub.GetActiveUserCount(); count != 3 {
		t.Errorf("expected active users 3, got %d", count)
	}

	// 1. Broadcast to specific user (User 100)
	userEvt := NewEvent(EventNotificationNew, map[string]string{"title": "Test Notif"})
	hub.BroadcastToUser(100, userEvt)

	select {
	case msg := <-c1.Send:
		if len(msg) == 0 {
			t.Errorf("expected non-empty message for c1")
		}
	case <-time.After(50 * time.Millisecond):
		t.Errorf("timeout waiting for c1 message")
	}

	// Ensure c2 did not receive c1's private message
	select {
	case <-c2.Send:
		t.Errorf("c2 should not receive message meant for user 100")
	default:
	}

	// 2. Broadcast to specific Role (Community Moderator)
	modEvt := NewEvent(EventModerationNewReport, map[string]string{"reportId": "5"})
	hub.BroadcastToRole("Community Moderator", modEvt)

	select {
	case msg := <-c2.Send:
		if len(msg) == 0 {
			t.Errorf("expected non-empty message for c2")
		}
	case <-time.After(50 * time.Millisecond):
		t.Errorf("timeout waiting for c2 role message")
	}

	// Ensure c3 (Admin) did not receive Moderator-only message
	select {
	case <-c3.Send:
		t.Errorf("c3 should not receive Moderator-only message")
	default:
	}

	// 3. Unregister
	hub.unregister <- c1
	time.Sleep(20 * time.Millisecond)

	if count := hub.GetOnlineCount(); count != 2 {
		t.Errorf("expected online count 2 after unregister, got %d", count)
	}
}
