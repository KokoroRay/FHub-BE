package handlers

import (
	"bytes"
	"context"
	"encoding/json"
	"net/http"
	"net/http/httptest"
	"testing"
	"time"

	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/internal/core/services"
)

// ─── Mock Service ─────────────────────────────────────────────────────────────

type mockCampaignService struct {
	createResult        *domain.NotificationCampaign
	createErr           error
	listResult          *ports.BroadcastListResult
	listErr             error
	detailResult        *domain.NotificationCampaign
	detailErr           error
	updateResult        *domain.NotificationCampaign
	updateErr           error
	deleteErr           error
	studentListResult   *ports.StudentBroadcastListResult
	studentListErr      error
	studentDetailResult *ports.StudentBroadcastDetailDto
	studentDetailErr    error
	markReadErr         error
}

func (m *mockCampaignService) CreateOfficialBroadcast(_ context.Context, _ ports.CreateBroadcastReq, _ int64, _ string) (*domain.NotificationCampaign, error) {
	return m.createResult, m.createErr
}
func (m *mockCampaignService) ListBroadcasts(_ context.Context, _ int64, _ string, _ ports.BroadcastFilter) (*ports.BroadcastListResult, error) {
	return m.listResult, m.listErr
}
func (m *mockCampaignService) GetBroadcastDetail(_ context.Context, _ int64, _ int64, _ string) (*domain.NotificationCampaign, error) {
	return m.detailResult, m.detailErr
}
func (m *mockCampaignService) UpdateBroadcast(_ context.Context, _ int64, _ int64, _ string, _ ports.UpdateBroadcastReq) (*domain.NotificationCampaign, error) {
	return m.updateResult, m.updateErr
}
func (m *mockCampaignService) DeleteOfficialBroadcast(_ context.Context, _ int64, _ int64, _ string) error {
	return m.deleteErr
}
func (m *mockCampaignService) ListBroadcastsForStudent(_ context.Context, _ int64, _ ports.StudentBroadcastFilter) (*ports.StudentBroadcastListResult, error) {
	return m.studentListResult, m.studentListErr
}
func (m *mockCampaignService) GetBroadcastDetailForStudent(_ context.Context, _ int64, _ int64, _, _, _ *int64) (*ports.StudentBroadcastDetailDto, error) {
	return m.studentDetailResult, m.studentDetailErr
}
func (m *mockCampaignService) MarkBroadcastAsReadForStudent(_ context.Context, _ int64, _ int64) error {
	return m.markReadErr
}

// ─── Test Router Helper ───────────────────────────────────────────────────────

func setupCampaignRouter(svc *mockCampaignService) http.Handler {
	h := NewCampaignHandler(svc)
	mux := http.NewServeMux()
	mux.HandleFunc("POST /api/communication/broadcasts", h.CreateBroadcast)
	mux.HandleFunc("GET /api/communication/broadcasts", h.ListBroadcasts)
	mux.HandleFunc("GET /api/communication/broadcasts/{id}", h.GetBroadcastDetail)
	mux.HandleFunc("PUT /api/communication/broadcasts/{id}", h.UpdateBroadcast)
	mux.HandleFunc("DELETE /api/communication/broadcasts/{id}", h.DeleteBroadcast)

	// Student Official Broadcasts endpoints (FE-11 / UC19)
	mux.HandleFunc("GET /api/communication/student/broadcasts", h.ListStudentBroadcasts)
	mux.HandleFunc("GET /api/communication/student/broadcasts/{id}", h.GetStudentBroadcastDetail)
	mux.HandleFunc("PATCH /api/communication/student/broadcasts/{id}/read", h.MarkStudentBroadcastAsRead)
	return mux
}

// fakeCampaign trả về một NotificationCampaign hợp lệ cho test.
func fakeCampaign(id int64) *domain.NotificationCampaign {
	now := time.Now()
	return &domain.NotificationCampaign{
		NotificationCampaignId: id,
		CreatedByAccountId:     10,
		CampaignType:           "OFFICIAL_BROADCAST",
		Title:                  "Test Broadcast",
		Body:                   "Test body",
		AudienceType:           "ALL",
		DeliveryChannels:       "IN_APP",
		Status:                 "PUBLISHED",
		SentAt:                 &now,
	}
}

// ─── POST /api/communication/broadcasts ───────────────────────────────────────

func TestCampaignHandler_CreateBroadcast_Success(t *testing.T) {
	mock := &mockCampaignService{createResult: fakeCampaign(1)}
	router := setupCampaignRouter(mock)

	body := `{"title":"Test Broadcast","body":"Content","audienceType":"ALL"}`
	req := httptest.NewRequest(http.MethodPost, "/api/communication/broadcasts", bytes.NewBufferString(body))
	req.Header.Set("X-User-Id", "4")
	req.Header.Set("X-Actor-Type", "staff")
	req.Header.Set("Content-Type", "application/json")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusCreated {
		t.Errorf("expected 201 Created, got %d | body: %s", w.Code, w.Body.String())
	}
}

func TestCampaignHandler_CreateBroadcast_Forbidden_StudentActor(t *testing.T) {
	mock := &mockCampaignService{createErr: services.ErrForbiddenAction}
	router := setupCampaignRouter(mock)

	body := `{"title":"Test Broadcast","body":"Content","audienceType":"ALL"}`
	req := httptest.NewRequest(http.MethodPost, "/api/communication/broadcasts", bytes.NewBufferString(body))
	req.Header.Set("X-User-Id", "5")
	req.Header.Set("X-Actor-Type", "user")
	req.Header.Set("Content-Type", "application/json")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusForbidden {
		t.Errorf("expected 403 Forbidden (BR-39), got %d | body: %s", w.Code, w.Body.String())
	}
}

func TestCampaignHandler_CreateBroadcast_Unauthorized_MissingHeader(t *testing.T) {
	mock := &mockCampaignService{}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodPost, "/api/communication/broadcasts", bytes.NewBufferString(`{}`))
	req.Header.Set("Content-Type", "application/json")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusUnauthorized {
		t.Errorf("expected 401, got %d", w.Code)
	}
}

func TestCampaignHandler_CreateBroadcast_InvalidJSON(t *testing.T) {
	mock := &mockCampaignService{}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodPost, "/api/communication/broadcasts", bytes.NewBufferString(`invalid-json`))
	req.Header.Set("X-User-Id", "4")
	req.Header.Set("X-Actor-Type", "staff")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusBadRequest {
		t.Errorf("expected 400, got %d", w.Code)
	}
}

func TestCampaignHandler_CreateBroadcast_ValidationError_Returns400(t *testing.T) {
	mock := &mockCampaignService{createErr: services.ErrBroadcastValidation}
	router := setupCampaignRouter(mock)

	body := `{"title":"X","body":"Body","audienceType":"ALL"}`
	req := httptest.NewRequest(http.MethodPost, "/api/communication/broadcasts", bytes.NewBufferString(body))
	req.Header.Set("X-User-Id", "4")
	req.Header.Set("X-Actor-Type", "staff")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusBadRequest {
		t.Errorf("expected 400, got %d", w.Code)
	}
}

func TestCampaignHandler_CreateBroadcast_ActorAccountNotFound_Returns404(t *testing.T) {
	mock := &mockCampaignService{createErr: services.ErrActorAccountNotFound}
	router := setupCampaignRouter(mock)

	body := `{"title":"Valid Title","body":"Body","audienceType":"ALL"}`
	req := httptest.NewRequest(http.MethodPost, "/api/communication/broadcasts", bytes.NewBufferString(body))
	req.Header.Set("X-User-Id", "99")
	req.Header.Set("X-Actor-Type", "staff")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusNotFound {
		t.Errorf("expected 404, got %d", w.Code)
	}
}

// ─── GET /api/communication/broadcasts ────────────────────────────────────────

func TestCampaignHandler_ListBroadcasts_Success(t *testing.T) {
	mock := &mockCampaignService{
		listResult: &ports.BroadcastListResult{
			Items:      []*domain.NotificationCampaign{fakeCampaign(1), fakeCampaign(2)},
			TotalCount: 2,
			PageNumber: 1,
			PageSize:   20,
		},
	}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodGet, "/api/communication/broadcasts?page=1&page_size=20", nil)
	req.Header.Set("X-User-Id", "4")
	req.Header.Set("X-Actor-Type", "staff")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusOK {
		t.Errorf("expected 200, got %d | body: %s", w.Code, w.Body.String())
	}

	var result ports.BroadcastListResult
	if err := json.NewDecoder(w.Body).Decode(&result); err != nil {
		t.Fatalf("failed to decode response: %v", err)
	}
	if result.TotalCount != 2 {
		t.Errorf("expected TotalCount=2, got %d", result.TotalCount)
	}
}

func TestCampaignHandler_ListBroadcasts_Unauthorized(t *testing.T) {
	mock := &mockCampaignService{}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodGet, "/api/communication/broadcasts", nil)
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusUnauthorized {
		t.Errorf("expected 401, got %d", w.Code)
	}
}

func TestCampaignHandler_ListBroadcasts_InvalidPage_Returns400(t *testing.T) {
	mock := &mockCampaignService{}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodGet, "/api/communication/broadcasts?page=abc", nil)
	req.Header.Set("X-User-Id", "4")
	req.Header.Set("X-Actor-Type", "staff")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusBadRequest {
		t.Errorf("expected 400, got %d", w.Code)
	}
}

func TestCampaignHandler_ListBroadcasts_InvalidPageSize_Returns400(t *testing.T) {
	mock := &mockCampaignService{}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodGet, "/api/communication/broadcasts?page_size=999", nil)
	req.Header.Set("X-User-Id", "4")
	req.Header.Set("X-Actor-Type", "staff")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusBadRequest {
		t.Errorf("expected 400, got %d", w.Code)
	}
}

// ─── GET /api/communication/broadcasts/{id} ───────────────────────────────────

func TestCampaignHandler_GetBroadcastDetail_Success(t *testing.T) {
	mock := &mockCampaignService{detailResult: fakeCampaign(1)}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodGet, "/api/communication/broadcasts/1", nil)
	req.Header.Set("X-User-Id", "4")
	req.Header.Set("X-Actor-Type", "staff")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusOK {
		t.Errorf("expected 200, got %d | body: %s", w.Code, w.Body.String())
	}
}

func TestCampaignHandler_GetBroadcastDetail_Unauthorized(t *testing.T) {
	mock := &mockCampaignService{}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodGet, "/api/communication/broadcasts/1", nil)
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusUnauthorized {
		t.Errorf("expected 401, got %d", w.Code)
	}
}

func TestCampaignHandler_GetBroadcastDetail_InvalidID_Returns400(t *testing.T) {
	mock := &mockCampaignService{}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodGet, "/api/communication/broadcasts/abc", nil)
	req.Header.Set("X-User-Id", "4")
	req.Header.Set("X-Actor-Type", "staff")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusBadRequest {
		t.Errorf("expected 400, got %d", w.Code)
	}
}

func TestCampaignHandler_GetBroadcastDetail_NotFound_Returns404(t *testing.T) {
	mock := &mockCampaignService{detailErr: services.ErrBroadcastNotFound}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodGet, "/api/communication/broadcasts/999", nil)
	req.Header.Set("X-User-Id", "4")
	req.Header.Set("X-Actor-Type", "staff")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusNotFound {
		t.Errorf("expected 404, got %d", w.Code)
	}
}

// ─── PUT /api/communication/broadcasts/{id} ───────────────────────────────────

func TestCampaignHandler_UpdateBroadcast_Success(t *testing.T) {
	mock := &mockCampaignService{updateResult: fakeCampaign(1)}
	router := setupCampaignRouter(mock)

	body := `{"title":"Updated Title","body":"Updated body"}`
	req := httptest.NewRequest(http.MethodPut, "/api/communication/broadcasts/1", bytes.NewBufferString(body))
	req.Header.Set("X-User-Id", "4")
	req.Header.Set("X-Actor-Type", "staff")
	req.Header.Set("Content-Type", "application/json")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusOK {
		t.Errorf("expected 200, got %d | body: %s", w.Code, w.Body.String())
	}
}

func TestCampaignHandler_UpdateBroadcast_Unauthorized(t *testing.T) {
	mock := &mockCampaignService{}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodPut, "/api/communication/broadcasts/1", bytes.NewBufferString(`{}`))
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusUnauthorized {
		t.Errorf("expected 401, got %d", w.Code)
	}
}

func TestCampaignHandler_UpdateBroadcast_AlreadyDeleted_Returns409(t *testing.T) {
	mock := &mockCampaignService{updateErr: services.ErrBroadcastAlreadyDeleted}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodPut, "/api/communication/broadcasts/1", bytes.NewBufferString(`{}`))
	req.Header.Set("X-User-Id", "4")
	req.Header.Set("X-Actor-Type", "staff")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusConflict {
		t.Errorf("expected 409 Conflict, got %d", w.Code)
	}
}

func TestCampaignHandler_UpdateBroadcast_InvalidStatus_Returns400(t *testing.T) {
	mock := &mockCampaignService{updateErr: services.ErrInvalidStatusTransition}
	router := setupCampaignRouter(mock)

	body := `{"status":"DELETED"}`
	req := httptest.NewRequest(http.MethodPut, "/api/communication/broadcasts/1", bytes.NewBufferString(body))
	req.Header.Set("X-User-Id", "4")
	req.Header.Set("X-Actor-Type", "staff")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusBadRequest {
		t.Errorf("expected 400, got %d", w.Code)
	}
}

// ─── DELETE /api/communication/broadcasts/{id} ────────────────────────────────

func TestCampaignHandler_DeleteBroadcast_Success(t *testing.T) {
	mock := &mockCampaignService{deleteErr: nil}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodDelete, "/api/communication/broadcasts/1", nil)
	req.Header.Set("X-User-Id", "4")
	req.Header.Set("X-Actor-Type", "staff")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusOK {
		t.Errorf("expected 200, got %d | body: %s", w.Code, w.Body.String())
	}
}

func TestCampaignHandler_DeleteBroadcast_Unauthorized(t *testing.T) {
	mock := &mockCampaignService{}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodDelete, "/api/communication/broadcasts/1", nil)
	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusUnauthorized {
		t.Errorf("expected 401, got %d", w.Code)
	}
}

func TestCampaignHandler_DeleteBroadcast_AlreadyDeleted_Returns409(t *testing.T) {
	mock := &mockCampaignService{deleteErr: services.ErrBroadcastAlreadyDeleted}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodDelete, "/api/communication/broadcasts/1", nil)
	req.Header.Set("X-User-Id", "4")
	req.Header.Set("X-Actor-Type", "staff")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusConflict {
		t.Errorf("expected 409 Conflict, got %d", w.Code)
	}
}

func TestCampaignHandler_DeleteBroadcast_NotFound_Returns404(t *testing.T) {
	mock := &mockCampaignService{deleteErr: services.ErrBroadcastNotFound}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodDelete, "/api/communication/broadcasts/999", nil)
	req.Header.Set("X-User-Id", "4")
	req.Header.Set("X-Actor-Type", "staff")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusNotFound {
		t.Errorf("expected 404, got %d", w.Code)
	}
}

func TestCampaignHandler_DeleteBroadcast_InvalidID_Returns400(t *testing.T) {
	mock := &mockCampaignService{}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodDelete, "/api/communication/broadcasts/abc", nil)
	req.Header.Set("X-User-Id", "4")
	req.Header.Set("X-Actor-Type", "staff")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusBadRequest {
		t.Errorf("expected 400, got %d", w.Code)
	}
}

// ─── Student Official Broadcast Endpoints (FE-11 / UC19.1 & UC19.2) ──────────

func TestCampaignHandler_ListStudentBroadcasts_Success(t *testing.T) {
	mock := &mockCampaignService{
		studentListResult: &ports.StudentBroadcastListResult{
			Items: []*ports.StudentBroadcastItemDto{
				{
					NotificationCampaignId: 10,
					Title:                  "Thông báo Học bổng",
					AudienceType:           "ALL",
					Status:                 "PUBLISHED",
					IsRead:                 false,
				},
			},
			TotalCount:  1,
			PageNumber:  1,
			PageSize:    20,
			UnreadCount: 1,
		},
	}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodGet, "/api/communication/student/broadcasts?page=1&page_size=20&search=hoc+bong", nil)
	req.Header.Set("X-User-Id", "5")
	req.Header.Set("X-Campus-Id", "1")
	req.Header.Set("X-Major-Id", "2")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusOK {
		t.Errorf("expected 200 OK, got %d | body: %s", w.Code, w.Body.String())
	}

	var res ports.StudentBroadcastListResult
	if err := json.NewDecoder(w.Body).Decode(&res); err != nil {
		t.Fatalf("failed to decode response: %v", err)
	}
	if res.TotalCount != 1 || res.UnreadCount != 1 {
		t.Errorf("expected TotalCount=1, UnreadCount=1, got %d, %d", res.TotalCount, res.UnreadCount)
	}
}

func TestCampaignHandler_GetStudentBroadcastDetail_Success(t *testing.T) {
	now := time.Now()
	mock := &mockCampaignService{
		studentDetailResult: &ports.StudentBroadcastDetailDto{
			NotificationCampaignId: 10,
			Title:                  "Thông báo Học bổng",
			Body:                   "Chi tiết học bổng học kỳ Fall",
			PublisherName:          "Phòng Công tác Sinh viên",
			AudienceType:           "ALL",
			Status:                 "PUBLISHED",
			IsRead:                 true,
			ReadAt:                 &now,
		},
	}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodGet, "/api/communication/student/broadcasts/10", nil)
	req.Header.Set("X-User-Id", "5")
	req.Header.Set("X-Campus-Id", "1")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusOK {
		t.Errorf("expected 200 OK, got %d | body: %s", w.Code, w.Body.String())
	}
}

func TestCampaignHandler_GetStudentBroadcastDetail_NotFound_IDOR(t *testing.T) {
	mock := &mockCampaignService{
		studentDetailErr: services.ErrBroadcastNotFound,
	}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodGet, "/api/communication/student/broadcasts/999", nil)
	req.Header.Set("X-User-Id", "5")
	req.Header.Set("X-Campus-Id", "1")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusNotFound {
		t.Errorf("expected 404 NotFound, got %d", w.Code)
	}
}

func TestCampaignHandler_MarkStudentBroadcastAsRead_Success(t *testing.T) {
	mock := &mockCampaignService{markReadErr: nil}
	router := setupCampaignRouter(mock)

	req := httptest.NewRequest(http.MethodPatch, "/api/communication/student/broadcasts/10/read", nil)
	req.Header.Set("X-User-Id", "5")

	w := httptest.NewRecorder()
	router.ServeHTTP(w, req)

	if w.Code != http.StatusOK {
		t.Errorf("expected 200 OK, got %d | body: %s", w.Code, w.Body.String())
	}
}
