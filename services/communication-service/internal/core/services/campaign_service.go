package services

import (
	"context"
	"errors"
	"fmt"
	"strings"
	"time"

	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/fhub/communication-service/pkg/logger"
	"gorm.io/gorm"
)

/*
LUỒNG DỮ LIỆU CAMPAIGN SERVICE - OFFICIAL BROADCAST (TỪ TRÊN XUỐNG DƯỚI):
1. Nhận yêu cầu từ `CampaignHandler` kèm `actorID`, `actorType` ("staff" hoặc "user") và `campusID`.
2. Kiểm tra quyền: Staff được tạo/sửa/xóa bản tin; Student chỉ được xem danh sách & chi tiết các bản tin `PUBLISHED` phù hợp đối tượng/campus (BR-39).
3. Gọi `ICampaignRepository` (`campaign_repository.go`) để truy vấn/lưu `NotificationCampaign` trong PostgreSQL (schema `"Communication"`).
4. Tổng hợp kết quả (kèm thông báo/trạng thái) và trả ngược về `CampaignHandler`.
*/

// ─── Sentinel Errors ──────────────────────────────────────────────────────────

var (
	// ErrBroadcastNotFound trả về khi không tìm thấy broadcast hoặc không thuộc về actor.
	// Cố ý dùng 404 thay vì 403 để tránh lộ sự tồn tại của record (IDOR guard).
	ErrBroadcastNotFound = errors.New("broadcast not found")

	// ErrBroadcastAlreadyDeleted trả về khi cố xoá / sửa broadcast đã bị xoá mềm.
	ErrBroadcastAlreadyDeleted = errors.New("broadcast has already been deleted")

	// ErrBroadcastValidation trả về khi dữ liệu đầu vào không hợp lệ.
	ErrBroadcastValidation = errors.New("validation error")

	// ErrActorAccountNotFound trả về khi actor chưa có CommunicationAccount.
	ErrActorAccountNotFound = errors.New("communication account not found for this actor")

	// ErrInvalidStatusTransition trả về khi client cố set Status = DELETED qua Update.
	ErrInvalidStatusTransition = errors.New("invalid status: only DRAFT and PUBLISHED are allowed via update")

	// ErrForbiddenAction trả về khi sinh viên cố tình thực hiện thao tác quản trị bản tin (BR-39).
	ErrForbiddenAction = errors.New("forbidden: student is not allowed to create, update, or delete official broadcasts")
)

// validAudienceTypes tập hợp các AudienceType hợp lệ.
var validAudienceTypes = map[string]bool{
	"ALL":            true,
	"CAMPUS":         true,
	"MAJOR":          true,
	"SPECIALIZATION": true,
}

// ─────────────────────────────────────────────────────────────────────────────

// campaignService triển khai nghiệp vụ quản lý chiến dịch thông báo chính thức (Official Broadcast).
type campaignService struct {
	repo ports.ICampaignRepository
}

// NewCampaignService khởi tạo service với dependency injection.
func NewCampaignService(repo ports.ICampaignRepository) ports.ICampaignService {
	return &campaignService{repo: repo}
}

// ─── Account Resolution ───────────────────────────────────────────────────────

// resolveActorAccount tra cứu CommunicationAccountId từ actorID và actorType.
//
//	actorType = "staff" → query theo StaffId  (School Representative)
//	actorType = "user"  → query theo UserId   (Student – dùng trong các service khác)
func (s *campaignService) resolveActorAccount(ctx context.Context, actorID int64, actorType string) (int64, error) {
	var (
		acc *domain.CommunicationAccount
		err error
	)
	if strings.EqualFold(actorType, "staff") {
		acc, err = s.repo.GetAccountByStaffID(ctx, actorID)
	} else {
		acc, err = s.repo.GetAccountByUserID(ctx, actorID)
	}
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return 0, ErrActorAccountNotFound
		}
		return 0, fmt.Errorf("resolving communication account: %w", err)
	}
	return acc.CommunicationAccountId, nil
}

// ─── Validation ──────────────────────────────────────────────────────────────

// validateCreateReq kiểm tra tính hợp lệ của CreateBroadcastReq.
func validateCreateReq(req ports.CreateBroadcastReq) error {
	title := strings.TrimSpace(req.Title)
	if len(title) < 3 || len(title) > 300 {
		return fmt.Errorf("%w: title must be between 3 and 300 characters", ErrBroadcastValidation)
	}
	if strings.TrimSpace(req.Body) == "" {
		return fmt.Errorf("%w: body is required", ErrBroadcastValidation)
	}
	at := strings.ToUpper(strings.TrimSpace(req.AudienceType))
	if !validAudienceTypes[at] {
		return fmt.Errorf("%w: audienceType must be one of ALL, CAMPUS, MAJOR, SPECIALIZATION", ErrBroadcastValidation)
	}
	if at == "CAMPUS" && req.TargetCampusID == nil {
		return fmt.Errorf("%w: targetCampusId is required when audienceType is CAMPUS", ErrBroadcastValidation)
	}
	if at == "MAJOR" && req.TargetMajorID == nil {
		return fmt.Errorf("%w: targetMajorId is required when audienceType is MAJOR", ErrBroadcastValidation)
	}
	if at == "SPECIALIZATION" && req.TargetSpecializationID == nil {
		return fmt.Errorf("%w: targetSpecializationId is required when audienceType is SPECIALIZATION", ErrBroadcastValidation)
	}
	return nil
}

// ─── Tạo thông báo chính thức (Official Broadcast) ────────────────────────────

// CreateOfficialBroadcast kiểm tra quyền staff, xác thực dữ liệu và tạo mới chiến dịch thông báo chính thức.
func (s *campaignService) CreateOfficialBroadcast(
	ctx context.Context,
	req ports.CreateBroadcastReq,
	actorID int64,
	actorType string,
) (*domain.NotificationCampaign, error) {
	// BR-39: Chỉ School Representative (staff) hoặc Admin mới được tạo broadcast
	if !strings.EqualFold(actorType, "staff") {
		return nil, ErrForbiddenAction
	}

	accountID, err := s.resolveActorAccount(ctx, actorID, actorType)
	if err != nil {
		return nil, err
	}

	if err := validateCreateReq(req); err != nil {
		return nil, err
	}

	deliveryChannels := strings.TrimSpace(req.DeliveryChannels)
	if deliveryChannels == "" {
		deliveryChannels = "IN_APP"
	}

	now := time.Now()
	campaign := &domain.NotificationCampaign{
		CreatedByAccountId:     accountID,
		CampaignType:           "OFFICIAL_BROADCAST",
		Title:                  strings.TrimSpace(req.Title),
		Body:                   strings.TrimSpace(req.Body),
		AudienceType:           strings.ToUpper(strings.TrimSpace(req.AudienceType)),
		TargetCampusId:         req.TargetCampusID,
		TargetMajorId:          req.TargetMajorID,
		TargetSpecializationId: req.TargetSpecializationID,
		DeliveryChannels:       deliveryChannels,
		IsMandatory:            req.IsMandatory,
		Status:                 "PUBLISHED",
		SentAt:                 &now,
	}

	if err := s.repo.Create(ctx, campaign); err != nil {
		logger.Error(fmt.Sprintf("CreateOfficialBroadcast failed | actorID: %d | actorType: %s | err: %v", actorID, actorType, err))
		return nil, fmt.Errorf("creating broadcast: %w", err)
	}

	logger.Info(fmt.Sprintf("Official broadcast created | campaignID: %d | actorID: %d | actorType: %s", campaign.NotificationCampaignId, actorID, actorType))
	return campaign, nil
}

// ─── Danh sách Broadcast (School Representative) ────────────────────────────────

// ListBroadcasts trả về danh sách phân trang các broadcast do chính actor tạo.
func (s *campaignService) ListBroadcasts(
	ctx context.Context,
	actorID int64,
	actorType string,
	filter ports.BroadcastFilter,
) (*ports.BroadcastListResult, error) {
	accountID, err := s.resolveActorAccount(ctx, actorID, actorType)
	if err != nil {
		return nil, err
	}

	filter.OwnerAccountID = accountID

	items, total, err := s.repo.List(ctx, filter)
	if err != nil {
		logger.Error(fmt.Sprintf("ListBroadcasts failed | actorID: %d | actorType: %s | err: %v", actorID, actorType, err))
		return nil, fmt.Errorf("listing broadcasts: %w", err)
	}

	page := filter.PageNumber
	if page < 1 {
		page = 1
	}
	size := filter.PageSize
	if size < 1 {
		size = 20
	}

	return &ports.BroadcastListResult{
		Items:      items,
		TotalCount: total,
		PageNumber: page,
		PageSize:   size,
	}, nil
}

// ─── Chi tiết Broadcast (School Representative) ─────────────────────────────────

// GetBroadcastDetail lấy chi tiết một broadcast và áp dụng IDOR guard theo chủ sở hữu.
func (s *campaignService) GetBroadcastDetail(
	ctx context.Context,
	id int64,
	actorID int64,
	actorType string,
) (*domain.NotificationCampaign, error) {
	accountID, err := s.resolveActorAccount(ctx, actorID, actorType)
	if err != nil {
		return nil, err
	}

	campaign, err := s.repo.GetByID(ctx, id)
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, ErrBroadcastNotFound
		}
		logger.Error(fmt.Sprintf("GetBroadcastDetail fetch failed | id: %d | err: %v", id, err))
		return nil, fmt.Errorf("fetching broadcast: %w", err)
	}

	// IDOR guard: trả về 404 thay vì 403 để không lộ sự tồn tại của record
	if campaign.CreatedByAccountId != accountID || campaign.Status == "DELETED" {
		return nil, ErrBroadcastNotFound
	}

	return campaign, nil
}

// ─── Cập nhật Broadcast ───────────────────────────────────────────────────────

// UpdateBroadcast cập nhật từng phần nội dung, đối tượng nhận và trạng thái của broadcast.
func (s *campaignService) UpdateBroadcast(
	ctx context.Context,
	id int64,
	actorID int64,
	actorType string,
	req ports.UpdateBroadcastReq,
) (*domain.NotificationCampaign, error) {
	// BR-39: Chỉ School Representative (staff) mới được sửa broadcast
	if !strings.EqualFold(actorType, "staff") {
		return nil, ErrForbiddenAction
	}

	accountID, err := s.resolveActorAccount(ctx, actorID, actorType)
	if err != nil {
		return nil, err
	}

	campaign, err := s.repo.GetByID(ctx, id)
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, ErrBroadcastNotFound
		}
		return nil, fmt.Errorf("fetching broadcast for update: %w", err)
	}

	// IDOR guard
	if campaign.CreatedByAccountId != accountID {
		return nil, ErrBroadcastNotFound
	}

	// Không cho sửa broadcast đã xoá mềm
	if campaign.Status == "DELETED" {
		return nil, ErrBroadcastAlreadyDeleted
	}

	// Partial update – chỉ cập nhật field có giá trị
	if title := strings.TrimSpace(req.Title); title != "" {
		if len(title) < 3 || len(title) > 300 {
			return nil, fmt.Errorf("%w: title must be between 3 and 300 characters", ErrBroadcastValidation)
		}
		campaign.Title = title
	}

	if body := strings.TrimSpace(req.Body); body != "" {
		campaign.Body = body
	}

	if at := strings.ToUpper(strings.TrimSpace(req.AudienceType)); at != "" {
		if !validAudienceTypes[at] {
			return nil, fmt.Errorf("%w: audienceType must be one of ALL, CAMPUS, MAJOR, SPECIALIZATION", ErrBroadcastValidation)
		}
		// Reset targets khi thay đổi audience type
		campaign.AudienceType = at
		campaign.TargetCampusId = req.TargetCampusID
		campaign.TargetMajorId = req.TargetMajorID
		campaign.TargetSpecializationId = req.TargetSpecializationID
		// Kiểm tra tính nhất quán sau khi cập nhật
		if at == "CAMPUS" && campaign.TargetCampusId == nil {
			return nil, fmt.Errorf("%w: targetCampusId is required when audienceType is CAMPUS", ErrBroadcastValidation)
		}
		if at == "MAJOR" && campaign.TargetMajorId == nil {
			return nil, fmt.Errorf("%w: targetMajorId is required when audienceType is MAJOR", ErrBroadcastValidation)
		}
		if at == "SPECIALIZATION" && campaign.TargetSpecializationId == nil {
			return nil, fmt.Errorf("%w: targetSpecializationId is required when audienceType is SPECIALIZATION", ErrBroadcastValidation)
		}
	}

	if req.IsMandatory != nil {
		campaign.IsMandatory = *req.IsMandatory
	}

	// State machine: chỉ cho DRAFT → PUBLISHED; DELETED chỉ qua DELETE endpoint
	if req.Status != nil {
		newStatus := strings.ToUpper(strings.TrimSpace(*req.Status))
		if newStatus != "DRAFT" && newStatus != "PUBLISHED" {
			return nil, ErrInvalidStatusTransition
		}
		campaign.Status = newStatus
	}

	campaign.UpdatedAt = time.Now()

	if err := s.repo.Update(ctx, campaign); err != nil {
		logger.Error(fmt.Sprintf("UpdateBroadcast failed | campaignID: %d | actorID: %d | err: %v", id, actorID, err))
		return nil, fmt.Errorf("updating broadcast: %w", err)
	}

	logger.Info(fmt.Sprintf("Broadcast updated | campaignID: %d | actorID: %d | actorType: %s", id, actorID, actorType))
	return campaign, nil
}

// ─── Xóa mềm Broadcast ────────────────────────────────────────────────────────

// DeleteOfficialBroadcast kiểm tra quyền sở hữu và đánh dấu xóa mềm broadcast (Status = DELETED).
func (s *campaignService) DeleteOfficialBroadcast(
	ctx context.Context,
	id int64,
	actorID int64,
	actorType string,
) error {
	// BR-39: Chỉ School Representative (staff) mới được xóa broadcast
	if !strings.EqualFold(actorType, "staff") {
		return ErrForbiddenAction
	}

	accountID, err := s.resolveActorAccount(ctx, actorID, actorType)
	if err != nil {
		return err
	}

	campaign, err := s.repo.GetByID(ctx, id)
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return ErrBroadcastNotFound
		}
		return fmt.Errorf("fetching broadcast for delete: %w", err)
	}

	// IDOR guard
	if campaign.CreatedByAccountId != accountID {
		return ErrBroadcastNotFound
	}

	if campaign.Status == "DELETED" {
		return ErrBroadcastAlreadyDeleted
	}

	campaign.Status = "DELETED"
	campaign.UpdatedAt = time.Now()

	if err := s.repo.Update(ctx, campaign); err != nil {
		logger.Error(fmt.Sprintf("DeleteOfficialBroadcast failed | campaignID: %d | actorID: %d | err: %v", id, actorID, err))
		return fmt.Errorf("deleting broadcast: %w", err)
	}

	logger.Info(fmt.Sprintf("Broadcast soft-deleted | campaignID: %d | actorID: %d | actorType: %s", id, actorID, actorType))
	return nil
}

// ─────────────────────────────────────────────────────────────────────────────
// Student Broadcast Operations (FE-11 / UC19 / WBS 11.10 - 11.11)
// ─────────────────────────────────────────────────────────────────────────────

// ListBroadcastsForStudent trả về danh sách broadcast dành cho sinh viên kèm trạng thái đọc (UC19.2 / WBS 11.10).
func (s *campaignService) ListBroadcastsForStudent(
	ctx context.Context,
	userID int64,
	filter ports.StudentBroadcastFilter,
) (*ports.StudentBroadcastListResult, error) {
	if userID <= 0 {
		return nil, ErrBroadcastValidation
	}

	var accountID int64
	acc, err := s.repo.GetAccountByUserID(ctx, userID)
	if err == nil && acc != nil {
		accountID = acc.CommunicationAccountId
	}
	filter.AccountID = accountID

	items, total, unread, err := s.repo.ListForStudent(ctx, filter)
	if err != nil {
		logger.Error(fmt.Sprintf("ListBroadcastsForStudent failed | userID: %d | err: %v", userID, err))
		return nil, fmt.Errorf("listing broadcasts for student: %w", err)
	}

	page := filter.PageNumber
	if page < 1 {
		page = 1
	}
	size := filter.PageSize
	if size < 1 {
		size = 20
	}

	return &ports.StudentBroadcastListResult{
		Items:       items,
		TotalCount:  total,
		PageNumber:  page,
		PageSize:    size,
		UnreadCount: unread,
	}, nil
}

// GetBroadcastDetailForStudent lấy chi tiết broadcast cho sinh viên và tự động đánh dấu đã đọc (UC19.1 / WBS 11.11).
func (s *campaignService) GetBroadcastDetailForStudent(
	ctx context.Context,
	id int64,
	userID int64,
	campusID, majorID, specID *int64,
) (*ports.StudentBroadcastDetailDto, error) {
	if id <= 0 {
		return nil, ErrBroadcastNotFound
	}

	var accountID int64
	acc, err := s.repo.GetAccountByUserID(ctx, userID)
	if err == nil && acc != nil {
		accountID = acc.CommunicationAccountId
	}

	detail, err := s.repo.GetDetailForStudent(ctx, id, accountID, campusID, majorID, specID)
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return nil, ErrBroadcastNotFound
		}
		logger.Error(fmt.Sprintf("GetBroadcastDetailForStudent failed | id: %d | userID: %d | err: %v", id, userID, err))
		return nil, fmt.Errorf("getting broadcast detail for student: %w", err)
	}

	// Tự động đánh dấu đã đọc khi sinh viên xem chi tiết bản tin
	if accountID > 0 && !detail.IsRead {
		now := time.Now()
		_ = s.repo.MarkAsReadForStudent(ctx, id, accountID)
		detail.IsRead = true
		detail.ReadAt = &now
	}

	return detail, nil
}

// MarkBroadcastAsReadForStudent đánh dấu thủ công sinh viên đã đọc broadcast.
func (s *campaignService) MarkBroadcastAsReadForStudent(
	ctx context.Context,
	id int64,
	userID int64,
) error {
	if id <= 0 {
		return ErrBroadcastNotFound
	}

	acc, err := s.repo.GetAccountByUserID(ctx, userID)
	if err != nil {
		if errors.Is(err, gorm.ErrRecordNotFound) {
			return ErrActorAccountNotFound
		}
		return fmt.Errorf("resolving account for mark read: %w", err)
	}

	return s.repo.MarkAsReadForStudent(ctx, id, acc.CommunicationAccountId)
}
