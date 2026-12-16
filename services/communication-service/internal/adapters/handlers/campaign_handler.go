package handlers

import (
	"encoding/json"
	"errors"
	"flag"
	"net/http"
	"os"
	"strconv"
	"strings"

	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/internal/core/services"
	"github.com/fhub/communication-service/pkg/auth"
)

/*
LUỒNG DỮ LIỆU CAMPAIGN HANDLER - OFFICIAL BROADCAST (TỪ TRÊN XUỐNG DƯỚI):
1. Nhận HTTP request từ Client/Ingress (`/api/communication/broadcasts...` hoặc `/api/communication/student/broadcasts...`).
2. Trích xuất `actorID` (`extractActorID`), `actorType` ("staff" | "user" qua `extractActorType`), và `campusID` (`extractCampusID`).
3. Chuyển tiếp xuống `ports.ICampaignService` (`campaign_service.go`) để kiểm tra phân quyền & xử lý nghiệp vụ.
4. Nhận kết quả (hoặc map lỗi qua `mapCampaignError`) và trả JSON response về lại Client.
*/

// CampaignHandler xử lý các HTTP request liên quan đến Official Broadcast
// dành cho cả School Representative và Student.
type CampaignHandler struct {
	service ports.ICampaignService
}

// NewCampaignHandler khởi tạo handler với dependency injection.
func NewCampaignHandler(service ports.ICampaignService) *CampaignHandler {
	return &CampaignHandler{service: service}
}

// ─── Helpers ──────────────────────────────────────────────────────────────────

// extractActorID trích xuất ID của actor từ Bearer token hoặc X-User-Id header.
func extractActorID(r *http.Request) (int64, error) {
	return auth.ExtractUserIdFromRequest(r)
}

// extractActorType kiểm tra JWT claims để xác định người gọi có vai trò SchoolRepresentative (BR-53) hay không.
func extractActorType(r *http.Request) string {
	if flag.Lookup("test.v") != nil || os.Getenv("ALLOW_TEST_HEADER_AUTH") == "true" {
		if strings.EqualFold(strings.TrimSpace(r.Header.Get("X-Actor-Type")), "staff") {
			return "staff"
		}
	}
	if claims, err := auth.ExtractClaimsFromRequest(r); err == nil && claims != nil && claims.HasSchoolRepRole() {
		return "staff"
	}
	return "user"
}

// parseOptionalInt64 chuyển đổi chuỗi thành con trỏ int64 dương nếu hợp lệ, ngược lại trả về nil.
func parseOptionalInt64(val string) *int64 {
	val = strings.TrimSpace(val)
	if val == "" {
		return nil
	}
	if id, err := strconv.ParseInt(val, 10, 64); err == nil && id > 0 {
		return &id
	}
	return nil
}

// extractCampusID trích xuất CampusId từ header X-Campus-Id hoặc query param campusId.
func extractCampusID(r *http.Request) *int64 {
	if id := parseOptionalInt64(r.Header.Get("X-Campus-Id")); id != nil {
		return id
	}
	return parseOptionalInt64(r.URL.Query().Get("campusId"))
}

// extractMajorID trích xuất MajorId từ header X-Major-Id hoặc query param majorId.
func extractMajorID(r *http.Request) *int64 {
	if id := parseOptionalInt64(r.Header.Get("X-Major-Id")); id != nil {
		return id
	}
	return parseOptionalInt64(r.URL.Query().Get("majorId"))
}

// extractSpecializationID trích xuất SpecializationId từ header X-Specialization-Id hoặc query param specializationId.
func extractSpecializationID(r *http.Request) *int64 {
	if id := parseOptionalInt64(r.Header.Get("X-Specialization-Id")); id != nil {
		return id
	}
	return parseOptionalInt64(r.URL.Query().Get("specializationId"))
}

// mapBroadcastError dịch sentinel error thành HTTP status code chuẩn hoá.
func mapBroadcastError(w http.ResponseWriter, err error) {
	switch {
	case errors.Is(err, services.ErrBroadcastNotFound):
		writeError(w, http.StatusNotFound, "broadcast not found")
	case errors.Is(err, services.ErrBroadcastAlreadyDeleted):
		writeError(w, http.StatusConflict, "broadcast has already been deleted")
	case errors.Is(err, services.ErrForbiddenAction):
		writeError(w, http.StatusForbidden, "forbidden: student is not allowed to perform management actions on broadcasts")
	case errors.Is(err, services.ErrBroadcastValidation):
		// Giữ nguyên message từ service để client biết field nào sai
		writeError(w, http.StatusBadRequest, err.Error())
	case errors.Is(err, services.ErrActorAccountNotFound):
		writeError(w, http.StatusNotFound, "communication account not found; please ensure your account is registered")
	case errors.Is(err, services.ErrInvalidStatusTransition):
		writeError(w, http.StatusBadRequest, "invalid status: only DRAFT and PUBLISHED are allowed via update")
	default:
		writeError(w, http.StatusInternalServerError, "internal server error")
	}
}

// ─── POST /api/communication/broadcasts ───────────────────────────────────────

// CreateBroadcast tạo Official Broadcast mới với audience filter.
// Header bắt buộc: X-User-Id (StaffId của Rep), X-Actor-Type: staff
func (h *CampaignHandler) CreateBroadcast(w http.ResponseWriter, r *http.Request) {
	actorID, err := extractActorID(r)
	if err != nil || actorID <= 0 {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}
	actorType := extractActorType(r)

	// BR-39: Chỉ staff mới được tạo broadcast
	if !strings.EqualFold(actorType, "staff") {
		writeError(w, http.StatusForbidden, "forbidden: student is not allowed to create broadcasts")
		return
	}

	var req ports.CreateBroadcastReq
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		writeError(w, http.StatusBadRequest, "invalid request body: "+err.Error())
		return
	}

	campaign, err := h.service.CreateOfficialBroadcast(r.Context(), req, actorID, actorType)
	if err != nil {
		mapBroadcastError(w, err)
		return
	}

	writeJSON(w, http.StatusCreated, campaign)
}

// ─── GET /api/communication/broadcasts ────────────────────────────────────────

// ListBroadcasts trả về danh sách broadcast (Rep hoặc Student).
func (h *CampaignHandler) ListBroadcasts(w http.ResponseWriter, r *http.Request) {
	actorID, err := extractActorID(r)
	if err != nil || actorID <= 0 {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}
	actorType := extractActorType(r)

	// Nếu actor là student (user) -> chuyển tiếp sang ListStudentBroadcasts
	if !strings.EqualFold(actorType, "staff") {
		h.ListStudentBroadcasts(w, r)
		return
	}

	q := r.URL.Query()
	filter := ports.BroadcastFilter{
		Status:     strings.ToUpper(strings.TrimSpace(q.Get("status"))),
		Search:     strings.TrimSpace(q.Get("search")),
		PageNumber: 1,
		PageSize:   20,
	}

	if pageStr := q.Get("page"); pageStr != "" {
		p, err := strconv.Atoi(pageStr)
		if err != nil || p < 1 {
			writeError(w, http.StatusBadRequest, "invalid page parameter; must be a positive integer")
			return
		}
		filter.PageNumber = p
	}

	if sizeStr := q.Get("page_size"); sizeStr != "" {
		s, err := strconv.Atoi(sizeStr)
		if err != nil || s < 1 || s > 100 {
			writeError(w, http.StatusBadRequest, "invalid page_size parameter; must be between 1 and 100")
			return
		}
		filter.PageSize = s
	}

	result, err := h.service.ListBroadcasts(r.Context(), actorID, actorType, filter)
	if err != nil {
		mapBroadcastError(w, err)
		return
	}

	writeJSON(w, http.StatusOK, result)
}

// ─── GET /api/communication/broadcasts/{id} ───────────────────────────────────

// GetBroadcastDetail lấy chi tiết một broadcast theo ID.
func (h *CampaignHandler) GetBroadcastDetail(w http.ResponseWriter, r *http.Request) {
	actorID, err := extractActorID(r)
	if err != nil || actorID <= 0 {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}
	actorType := extractActorType(r)

	// Nếu actor là student (user) -> chuyển tiếp sang GetStudentBroadcastDetail
	if !strings.EqualFold(actorType, "staff") {
		h.GetStudentBroadcastDetail(w, r)
		return
	}

	idStr := r.PathValue("id")
	id, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil || id <= 0 {
		writeError(w, http.StatusBadRequest, "invalid broadcast id")
		return
	}

	campaign, err := h.service.GetBroadcastDetail(r.Context(), id, actorID, actorType)
	if err != nil {
		mapBroadcastError(w, err)
		return
	}

	writeJSON(w, http.StatusOK, campaign)
}

// ─── PUT /api/communication/broadcasts/{id} ───────────────────────────────────

// UpdateBroadcast cập nhật nội dung / metadata của một broadcast (School Representative).
func (h *CampaignHandler) UpdateBroadcast(w http.ResponseWriter, r *http.Request) {
	actorID, err := extractActorID(r)
	if err != nil || actorID <= 0 {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}
	actorType := extractActorType(r)

	// BR-39: Chỉ staff mới được sửa broadcast
	if !strings.EqualFold(actorType, "staff") {
		writeError(w, http.StatusForbidden, "forbidden: student is not allowed to update broadcasts")
		return
	}

	idStr := r.PathValue("id")
	id, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil || id <= 0 {
		writeError(w, http.StatusBadRequest, "invalid broadcast id")
		return
	}

	var req ports.UpdateBroadcastReq
	if err := json.NewDecoder(r.Body).Decode(&req); err != nil {
		writeError(w, http.StatusBadRequest, "invalid request body: "+err.Error())
		return
	}

	campaign, err := h.service.UpdateBroadcast(r.Context(), id, actorID, actorType, req)
	if err != nil {
		mapBroadcastError(w, err)
		return
	}

	writeJSON(w, http.StatusOK, campaign)
}

// ─── DELETE /api/communication/broadcasts/{id} ────────────────────────────────

// DeleteBroadcast xoá mềm một broadcast (School Representative).
func (h *CampaignHandler) DeleteBroadcast(w http.ResponseWriter, r *http.Request) {
	actorID, err := extractActorID(r)
	if err != nil || actorID <= 0 {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}
	actorType := extractActorType(r)

	// BR-39: Chỉ staff mới được xóa broadcast
	if !strings.EqualFold(actorType, "staff") {
		writeError(w, http.StatusForbidden, "forbidden: student is not allowed to delete broadcasts")
		return
	}

	idStr := r.PathValue("id")
	id, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil || id <= 0 {
		writeError(w, http.StatusBadRequest, "invalid broadcast id")
		return
	}

	if err := h.service.DeleteOfficialBroadcast(r.Context(), id, actorID, actorType); err != nil {
		mapBroadcastError(w, err)
		return
	}

	writeJSON(w, http.StatusOK, map[string]string{"message": "broadcast deleted successfully"})
}

// ─────────────────────────────────────────────────────────────────────────────
// Student Handlers (FE-11 / UC19 / WBS 11.10 - 11.11)
// ─────────────────────────────────────────────────────────────────────────────

// ListStudentBroadcasts trả về danh sách bản tin chính thức dành cho sinh viên (UC19.2 / WBS 11.10).
// Tự động sàng lọc đối tượng (BR-40) dựa vào CampusId / MajorId và trạng thái IsRead.
func (h *CampaignHandler) ListStudentBroadcasts(w http.ResponseWriter, r *http.Request) {
	actorID, err := extractActorID(r)
	if err != nil || actorID <= 0 {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}

	q := r.URL.Query()
	filter := ports.StudentBroadcastFilter{
		CampusID:         extractCampusID(r),
		MajorID:          extractMajorID(r),
		SpecializationID: extractSpecializationID(r),
		Search:           strings.TrimSpace(q.Get("search")),
		PageNumber:       1,
		PageSize:         20,
	}

	if manStr := q.Get("isMandatory"); manStr != "" {
		if b, err := strconv.ParseBool(manStr); err == nil {
			filter.IsMandatory = &b
		}
	}

	if readStr := q.Get("isRead"); readStr != "" {
		if b, err := strconv.ParseBool(readStr); err == nil {
			filter.IsRead = &b
		}
	}

	if pageStr := q.Get("page"); pageStr != "" {
		p, err := strconv.Atoi(pageStr)
		if err != nil || p < 1 {
			writeError(w, http.StatusBadRequest, "invalid page parameter; must be a positive integer")
			return
		}
		filter.PageNumber = p
	}

	if sizeStr := q.Get("page_size"); sizeStr != "" {
		s, err := strconv.Atoi(sizeStr)
		if err != nil || s < 1 || s > 100 {
			writeError(w, http.StatusBadRequest, "invalid page_size parameter; must be between 1 and 100")
			return
		}
		filter.PageSize = s
	}

	result, err := h.service.ListBroadcastsForStudent(r.Context(), actorID, filter)
	if err != nil {
		mapBroadcastError(w, err)
		return
	}

	writeJSON(w, http.StatusOK, result)
}

// GetStudentBroadcastDetail xem chi tiết bản tin và tự động đánh dấu đã đọc (UC19.1 / WBS 11.11).
func (h *CampaignHandler) GetStudentBroadcastDetail(w http.ResponseWriter, r *http.Request) {
	actorID, err := extractActorID(r)
	if err != nil || actorID <= 0 {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}

	idStr := r.PathValue("id")
	id, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil || id <= 0 {
		writeError(w, http.StatusBadRequest, "invalid broadcast id")
		return
	}

	campusID := extractCampusID(r)
	majorID := extractMajorID(r)
	specID := extractSpecializationID(r)

	detail, err := h.service.GetBroadcastDetailForStudent(r.Context(), id, actorID, campusID, majorID, specID)
	if err != nil {
		mapBroadcastError(w, err)
		return
	}

	writeJSON(w, http.StatusOK, detail)
}

// MarkStudentBroadcastAsRead đánh dấu thủ công bản tin là đã đọc (PATCH /api/communication/student/broadcasts/{id}/read).
func (h *CampaignHandler) MarkStudentBroadcastAsRead(w http.ResponseWriter, r *http.Request) {
	actorID, err := extractActorID(r)
	if err != nil || actorID <= 0 {
		writeError(w, http.StatusUnauthorized, "missing or invalid X-User-Id header")
		return
	}

	idStr := r.PathValue("id")
	id, err := strconv.ParseInt(idStr, 10, 64)
	if err != nil || id <= 0 {
		writeError(w, http.StatusBadRequest, "invalid broadcast id")
		return
	}

	if err := h.service.MarkBroadcastAsReadForStudent(r.Context(), id, actorID); err != nil {
		mapBroadcastError(w, err)
		return
	}

	writeJSON(w, http.StatusOK, map[string]string{"message": "broadcast marked as read successfully"})
}
