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
)

// validAudienceTypes tập hợp các AudienceType hợp lệ.
var validAudienceTypes = map[string]bool{
	"ALL":            true,
	"CAMPUS":         true,
	"MAJOR":          true,
	"SPECIALIZATION": true,
}

// ─────────────────────────────────────────────────────────────────────────────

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

// ─── Validation ───────────────────────────────────────────────────────────────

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

// ─── Create Official Broadcast ────────────────────────────────────────────────

func (s *campaignService) CreateOfficialBroadcast(
	ctx context.Context,
	req ports.CreateBroadcastReq,
	actorID int64,
	actorType string,
) (*domain.NotificationCampaign, error) {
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

// ─── List Broadcasts ──────────────────────────────────────────────────────────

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

	// Gán OwnerAccountID sau khi đã xác minh actor
	filter.OwnerAccountID = accountID

	// Chuẩn hoá phân trang
	if filter.PageNumber < 1 {
		filter.PageNumber = 1
	}
	if filter.PageSize < 1 || filter.PageSize > 100 {
		filter.PageSize = 20
	}

	items, total, err := s.repo.List(ctx, filter)
	if err != nil {
		logger.Error(fmt.Sprintf("ListBroadcasts failed | actorID: %d | actorType: %s | err: %v", actorID, actorType, err))
		return nil, fmt.Errorf("listing broadcasts: %w", err)
	}

	return &ports.BroadcastListResult{
		Items:      items,
		TotalCount: total,
		PageNumber: filter.PageNumber,
		PageSize:   filter.PageSize,
	}, nil
}

// ─── Get Broadcast Detail ─────────────────────────────────────────────────────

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

// ─── Update Broadcast ─────────────────────────────────────────────────────────

func (s *campaignService) UpdateBroadcast(
	ctx context.Context,
	id int64,
	actorID int64,
	actorType string,
	req ports.UpdateBroadcastReq,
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

	// State machine: chỉ cho DRAFT ↔ PUBLISHED; DELETED chỉ qua DELETE endpoint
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

// ─── Delete Official Broadcast ────────────────────────────────────────────────

func (s *campaignService) DeleteOfficialBroadcast(
	ctx context.Context,
	id int64,
	actorID int64,
	actorType string,
) error {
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
