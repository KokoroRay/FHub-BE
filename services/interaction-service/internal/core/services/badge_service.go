package services

import (
	"context"
	"strings"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
)

type BadgeService struct {
	badgeRepo ports.IBadgeRepository
}

func NewBadgeService(badgeRepo ports.IBadgeRepository) ports.IBadgeService {
	return &BadgeService{badgeRepo: badgeRepo}
}

func (s *BadgeService) CreateBadge(ctx context.Context, req *domain.CreateBadgeRequest) (*domain.Badge, error) {
	if req == nil {
		return nil, domain.ErrInvalidInput
	}

	code := strings.ToUpper(strings.TrimSpace(req.BadgeCode))
	name := strings.TrimSpace(req.BadgeName)

	if code == "" || name == "" || req.PointThreshold < 0 {
		return nil, domain.ErrInvalidInput
	}
	if len(code) > 50 || len(name) > 100 {
		return nil, domain.ErrInvalidInput
	}

	existingCode, err := s.badgeRepo.GetByCode(ctx, code)
	if err != nil {
		return nil, err
	}
	if existingCode != nil {
		return nil, domain.ErrBadgeCodeExists
	}

	existingName, err := s.badgeRepo.GetByName(ctx, name)
	if err != nil {
		return nil, err
	}
	if existingName != nil {
		return nil, domain.ErrBadgeNameExists
	}

	isActive := true
	if req.IsActive != nil {
		isActive = *req.IsActive
	}

	badge := &domain.Badge{
		BadgeCode:      code,
		BadgeName:      name,
		Description:    strings.TrimSpace(req.Description),
		IconURL:        strings.TrimSpace(req.IconURL),
		PointThreshold: req.PointThreshold,
		IsActive:       isActive,
		CreatedAt:      time.Now().UTC(),
	}

	if err := s.badgeRepo.Create(ctx, badge); err != nil {
		return nil, err
	}

	return badge, nil
}

func (s *BadgeService) GetBadgeByID(ctx context.Context, id int) (*domain.Badge, error) {
	if id <= 0 {
		return nil, domain.ErrBadgeNotFound
	}
	return s.badgeRepo.GetByID(ctx, id)
}

func (s *BadgeService) GetBadgesList(ctx context.Context, search string, isActive *bool) ([]domain.Badge, error) {
	return s.badgeRepo.GetAll(ctx, search, isActive)
}

func (s *BadgeService) UpdateBadge(ctx context.Context, id int, req *domain.UpdateBadgeRequest) (*domain.Badge, error) {
	if id <= 0 || req == nil {
		return nil, domain.ErrInvalidInput
	}

	existing, err := s.badgeRepo.GetByID(ctx, id)
	if err != nil {
		return nil, err
	}

	code := strings.ToUpper(strings.TrimSpace(req.BadgeCode))
	name := strings.TrimSpace(req.BadgeName)

	if code == "" || name == "" || req.PointThreshold < 0 {
		return nil, domain.ErrInvalidInput
	}
	if len(code) > 50 || len(name) > 100 {
		return nil, domain.ErrInvalidInput
	}

	if !strings.EqualFold(existing.BadgeCode, code) {
		byCode, err := s.badgeRepo.GetByCode(ctx, code)
		if err != nil {
			return nil, err
		}
		if byCode != nil && byCode.BadgeID != id {
			return nil, domain.ErrBadgeCodeExists
		}
	}

	if !strings.EqualFold(existing.BadgeName, name) {
		byName, err := s.badgeRepo.GetByName(ctx, name)
		if err != nil {
			return nil, err
		}
		if byName != nil && byName.BadgeID != id {
			return nil, domain.ErrBadgeNameExists
		}
	}

	existing.BadgeCode = code
	existing.BadgeName = name
	existing.Description = strings.TrimSpace(req.Description)
	existing.IconURL = strings.TrimSpace(req.IconURL)
	existing.PointThreshold = req.PointThreshold

	if req.IsActive != nil {
		existing.IsActive = *req.IsActive
	}

	if err := s.badgeRepo.Update(ctx, existing); err != nil {
		return nil, err
	}

	return existing, nil
}

func (s *BadgeService) DeleteBadge(ctx context.Context, id int) error {
	if id <= 0 {
		return domain.ErrBadgeNotFound
	}

	_, err := s.badgeRepo.GetByID(ctx, id)
	if err != nil {
		return err
	}

	inUse, err := s.badgeRepo.IsInUse(ctx, id)
	if err != nil {
		return err
	}
	if inUse {
		return domain.ErrBadgeInUse
	}

	return s.badgeRepo.Delete(ctx, id)
}
