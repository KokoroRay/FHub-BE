package services

import (
	"context"
	"fmt"
	"strings"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
)

type badgeService struct {
	badgeRepo     ports.IBadgeRepository
	userBadgeRepo ports.IUserBadgeRepository
	accountRepo   ports.IEngagementAccountRepository
}

func NewBadgeService(
	badgeRepo ports.IBadgeRepository,
	userBadgeRepo ports.IUserBadgeRepository,
	accountRepo ports.IEngagementAccountRepository,
) ports.IBadgeService {
	return &badgeService{
		badgeRepo:     badgeRepo,
		userBadgeRepo: userBadgeRepo,
		accountRepo:   accountRepo,
	}
}

func (s *badgeService) getOrCreateAccount(ctx context.Context, userId int64) (*domain.EngagementAccount, error) {
	account, err := s.accountRepo.GetByUserId(ctx, userId)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if account == nil {
		account = &domain.EngagementAccount{
			UserId:          userId,
			ReputationScore: 0,
			IsActive:        true,
			CreatedAt:       time.Now().UTC(),
			UpdatedAt:       time.Now().UTC(),
		}
		if err := s.accountRepo.Create(ctx, account); err != nil {
			return nil, domain.ErrInternal
		}
	}
	return account, nil
}

func (s *badgeService) EvaluateAndAward(ctx context.Context, userId int64) (*domain.BadgeEvaluationResult, error) {
	if userId <= 0 {
		return nil, domain.ErrInvalidInput
	}

	account, err := s.getOrCreateAccount(ctx, userId)
	if err != nil {
		return nil, err
	}
	if !account.IsActive {
		return nil, domain.ErrAccountDeactivated
	}

	// 1. Fetch all active badges
	activeBadges, err := s.badgeRepo.ListActive(ctx)
	if err != nil {
		return nil, domain.ErrInternal
	}

	// 2. Fetch already awarded active badges for user
	userBadges, err := s.userBadgeRepo.ListActiveByAccountId(ctx, account.EngagementAccountId)
	if err != nil {
		return nil, domain.ErrInternal
	}

	ownedBadgeIds := make(map[int64]bool, len(userBadges))
	for _, ub := range userBadges {
		ownedBadgeIds[ub.BadgeId] = true
	}

	var newlyAwarded []domain.UserBadgeResponse

	// 3. Evaluate criteria for unearned badges
	for _, badge := range activeBadges {
		if ownedBadgeIds[badge.BadgeId] {
			continue // Already owned
		}

		isEligible := false
		var reason string

		switch strings.ToUpper(badge.CriteriaType) {
		case "KARMA_THRESHOLD":
			if account.ReputationScore >= badge.CriteriaValue {
				isEligible = true
				reason = fmt.Sprintf("Reached Karma threshold of %d points (current: %d)", badge.CriteriaValue, account.ReputationScore)
			}
		case "MANUAL_AWARD":
			// Manual badges can only be awarded directly by administrator
			isEligible = false
		default:
			// For generic point criteria
			if account.ReputationScore >= badge.CriteriaValue && badge.CriteriaValue > 0 {
				isEligible = true
				reason = fmt.Sprintf("Achieved criteria requirement for %s", badge.BadgeName)
			}
		}

		if isEligible {
			now := time.Now().UTC()
			ub := &domain.UserBadge{
				BadgeId:             badge.BadgeId,
				EngagementAccountId: account.EngagementAccountId,
				AwardReason:         &reason,
				AwardedAt:           now,
			}

			if err := s.userBadgeRepo.Create(ctx, ub); err == nil {
				ownedBadgeIds[badge.BadgeId] = true
				newlyAwarded = append(newlyAwarded, domain.UserBadgeResponse{
					UserBadgeId: ub.UserBadgeId,
					UserId:      userId,
					BadgeId:     badge.BadgeId,
					BadgeCode:   badge.BadgeCode,
					BadgeName:   badge.BadgeName,
					Description: badge.Description,
					IconUrl:     badge.IconUrl,
					AwardReason: &reason,
					AwardedAt:   now,
				})
			}
		}
	}

	return &domain.BadgeEvaluationResult{
		UserId:           userId,
		CurrentKarma:     account.ReputationScore,
		EvaluatedBadges:  len(activeBadges),
		NewBadgesAwarded: newlyAwarded,
	}, nil
}

func (s *badgeService) AwardManual(ctx context.Context, adminId int64, req domain.AwardBadgeRequest) (*domain.UserBadgeResponse, error) {
	if req.UserId <= 0 || strings.TrimSpace(req.BadgeCode) == "" {
		return nil, domain.ErrInvalidInput
	}

	account, err := s.getOrCreateAccount(ctx, req.UserId)
	if err != nil {
		return nil, err
	}
	if !account.IsActive {
		return nil, domain.ErrAccountDeactivated
	}

	badge, err := s.badgeRepo.GetByCode(ctx, req.BadgeCode)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if badge == nil {
		return nil, domain.ErrBadgeNotFound
	}
	if !badge.IsActive {
		return nil, domain.ErrBadgeInactive
	}

	// Check if already active
	existing, err := s.userBadgeRepo.GetByAccountAndBadge(ctx, account.EngagementAccountId, badge.BadgeId)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if existing != nil && existing.RevokedAt == nil {
		return nil, domain.ErrBadgeAlreadyAwarded
	}

	reason := fmt.Sprintf("Manually awarded by Admin #%d", adminId)
	if req.AwardReason != nil && strings.TrimSpace(*req.AwardReason) != "" {
		reason = strings.TrimSpace(*req.AwardReason)
	}

	now := time.Now().UTC()
	ub := &domain.UserBadge{
		BadgeId:             badge.BadgeId,
		EngagementAccountId: account.EngagementAccountId,
		AwardReason:         &reason,
		AwardedAt:           now,
	}

	if err := s.userBadgeRepo.Create(ctx, ub); err != nil {
		return nil, domain.ErrInternal
	}

	return &domain.UserBadgeResponse{
		UserBadgeId: ub.UserBadgeId,
		UserId:      req.UserId,
		BadgeId:     badge.BadgeId,
		BadgeCode:   badge.BadgeCode,
		BadgeName:   badge.BadgeName,
		Description: badge.Description,
		IconUrl:     badge.IconUrl,
		AwardReason: &reason,
		AwardedAt:   now,
	}, nil
}

func (s *badgeService) RevokeBadge(ctx context.Context, adminId int64, req domain.RevokeBadgeRequest) error {
	if req.UserBadgeId <= 0 {
		return domain.ErrInvalidInput
	}

	ub, err := s.userBadgeRepo.GetById(ctx, req.UserBadgeId)
	if err != nil {
		return domain.ErrInternal
	}
	if ub == nil || ub.RevokedAt != nil {
		return domain.ErrBadgeNotAwarded
	}

	now := time.Now().UTC()
	return s.userBadgeRepo.Revoke(ctx, req.UserBadgeId, now)
}

func (s *badgeService) GetUserBadges(ctx context.Context, userId int64) ([]domain.UserBadgeResponse, error) {
	if userId <= 0 {
		return nil, domain.ErrInvalidInput
	}

	account, err := s.accountRepo.GetByUserId(ctx, userId)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if account == nil {
		return []domain.UserBadgeResponse{}, nil
	}

	userBadges, err := s.userBadgeRepo.ListActiveByAccountId(ctx, account.EngagementAccountId)
	if err != nil {
		return nil, domain.ErrInternal
	}

	res := make([]domain.UserBadgeResponse, 0, len(userBadges))
	for _, ub := range userBadges {
		badgeCode := ""
		badgeName := ""
		var desc *string
		var icon *string

		if ub.Badge != nil {
			badgeCode = ub.Badge.BadgeCode
			badgeName = ub.Badge.BadgeName
			desc = ub.Badge.Description
			icon = ub.Badge.IconUrl
		}

		res = append(res, domain.UserBadgeResponse{
			UserBadgeId: ub.UserBadgeId,
			UserId:      userId,
			BadgeId:     ub.BadgeId,
			BadgeCode:   badgeCode,
			BadgeName:   badgeName,
			Description: desc,
			IconUrl:     icon,
			AwardReason: ub.AwardReason,
			AwardedAt:   ub.AwardedAt,
			RevokedAt:   ub.RevokedAt,
		})
	}

	return res, nil
}

func (s *badgeService) CreateBadge(ctx context.Context, req domain.CreateBadgeRequest) (*domain.BadgeResponse, error) {
	if strings.TrimSpace(req.BadgeCode) == "" && strings.TrimSpace(req.Code) != "" {
		req.BadgeCode = req.Code
	}
	if strings.TrimSpace(req.BadgeName) == "" && strings.TrimSpace(req.Name) != "" {
		req.BadgeName = req.Name
	}
	if req.IconUrl == nil && req.Icon != nil {
		req.IconUrl = req.Icon
	}
	if strings.TrimSpace(req.CriteriaType) == "" {
		if strings.TrimSpace(req.TriggerCriteria) != "" {
			req.CriteriaType = req.TriggerCriteria
		} else if strings.TrimSpace(req.Category) != "" {
			req.CriteriaType = req.Category
		}
	}
	if req.CriteriaValue == 0 && req.PointValue != 0 {
		req.CriteriaValue = req.PointValue
	}

	if strings.TrimSpace(req.BadgeCode) == "" || strings.TrimSpace(req.BadgeName) == "" || strings.TrimSpace(req.CriteriaType) == "" || req.CriteriaValue < 0 {
		return nil, domain.ErrInvalidInput
	}

	existing, err := s.badgeRepo.GetByCode(ctx, req.BadgeCode)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if existing != nil {
		return nil, domain.ErrBadgeAlreadyExists
	}

	isActive := true
	if req.IsActive != nil {
		isActive = *req.IsActive
	}

	now := time.Now().UTC()
	badge := &domain.Badge{
		BadgeCode:     strings.ToUpper(strings.TrimSpace(req.BadgeCode)),
		BadgeName:     strings.TrimSpace(req.BadgeName),
		Description:   req.Description,
		IconUrl:       req.IconUrl,
		CriteriaType:  strings.ToUpper(strings.TrimSpace(req.CriteriaType)),
		CriteriaValue: req.CriteriaValue,
		IsActive:      isActive,
		CreatedAt:     now,
		UpdatedAt:     now,
	}

	if err := s.badgeRepo.Create(ctx, badge); err != nil {
		return nil, domain.ErrInternal
	}

	return &domain.BadgeResponse{
		BadgeId:          badge.BadgeId,
		BadgeCode:        badge.BadgeCode,
		BadgeName:        badge.BadgeName,
		Description:      badge.Description,
		IconUrl:          badge.IconUrl,
		CriteriaType:     badge.CriteriaType,
		CriteriaValue:    badge.CriteriaValue,
		IsActive:         badge.IsActive,
		CreatedByStaffId: badge.CreatedByStaffId,
		UpdatedByStaffId: badge.UpdatedByStaffId,
		CreatedAt:        badge.CreatedAt,
		UpdatedAt:        badge.UpdatedAt,
	}, nil
}

func (s *badgeService) UpdateBadge(ctx context.Context, badgeId int64, req domain.UpdateBadgeRequest) (*domain.BadgeResponse, error) {
	if strings.TrimSpace(req.BadgeName) == "" && strings.TrimSpace(req.Name) != "" {
		req.BadgeName = req.Name
	}
	if req.IconUrl == nil && req.Icon != nil {
		req.IconUrl = req.Icon
	}
	if strings.TrimSpace(req.CriteriaType) == "" {
		if strings.TrimSpace(req.TriggerCriteria) != "" {
			req.CriteriaType = req.TriggerCriteria
		} else if strings.TrimSpace(req.Category) != "" {
			req.CriteriaType = req.Category
		}
	}
	if req.CriteriaValue == 0 && req.PointValue != 0 {
		req.CriteriaValue = req.PointValue
	}

	if badgeId <= 0 || strings.TrimSpace(req.BadgeName) == "" || strings.TrimSpace(req.CriteriaType) == "" || req.CriteriaValue < 0 {
		return nil, domain.ErrInvalidInput
	}

	badge, err := s.badgeRepo.GetById(ctx, badgeId)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if badge == nil {
		return nil, domain.ErrBadgeNotFound
	}

	badge.BadgeName = strings.TrimSpace(req.BadgeName)
	badge.Description = req.Description
	badge.IconUrl = req.IconUrl
	badge.CriteriaType = strings.ToUpper(strings.TrimSpace(req.CriteriaType))
	badge.CriteriaValue = req.CriteriaValue
	if req.IsActive != nil {
		badge.IsActive = *req.IsActive
	}
	badge.UpdatedAt = time.Now().UTC()

	if err := s.badgeRepo.Update(ctx, badge); err != nil {
		return nil, domain.ErrInternal
	}

	return &domain.BadgeResponse{
		BadgeId:          badge.BadgeId,
		BadgeCode:        badge.BadgeCode,
		BadgeName:        badge.BadgeName,
		Description:      badge.Description,
		IconUrl:          badge.IconUrl,
		CriteriaType:     badge.CriteriaType,
		CriteriaValue:    badge.CriteriaValue,
		IsActive:         badge.IsActive,
		CreatedByStaffId: badge.CreatedByStaffId,
		UpdatedByStaffId: badge.UpdatedByStaffId,
		CreatedAt:        badge.CreatedAt,
		UpdatedAt:        badge.UpdatedAt,
	}, nil
}

func (s *badgeService) DeleteBadge(ctx context.Context, badgeId int64) error {
	if badgeId <= 0 {
		return domain.ErrInvalidInput
	}

	badge, err := s.badgeRepo.GetById(ctx, badgeId)
	if err != nil {
		return domain.ErrInternal
	}
	if badge == nil {
		return domain.ErrBadgeNotFound
	}

	// Referential integrity guard: ensure badge hasn't been awarded to users
	count, err := s.userBadgeRepo.CountByBadgeId(ctx, badgeId)
	if err != nil {
		return domain.ErrInternal
	}
	if count > 0 {
		return domain.ErrBadgeInUse
	}

	return s.badgeRepo.Delete(ctx, badgeId)
}

func (s *badgeService) GetBadgeById(ctx context.Context, badgeId int64) (*domain.BadgeResponse, error) {
	if badgeId <= 0 {
		return nil, domain.ErrInvalidInput
	}

	b, err := s.badgeRepo.GetById(ctx, badgeId)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if b == nil {
		return nil, domain.ErrBadgeNotFound
	}

	return &domain.BadgeResponse{
		BadgeId:          b.BadgeId,
		BadgeCode:        b.BadgeCode,
		BadgeName:        b.BadgeName,
		Description:      b.Description,
		IconUrl:          b.IconUrl,
		CriteriaType:     b.CriteriaType,
		CriteriaValue:    b.CriteriaValue,
		IsActive:         b.IsActive,
		CreatedByStaffId: b.CreatedByStaffId,
		UpdatedByStaffId: b.UpdatedByStaffId,
		CreatedAt:        b.CreatedAt,
		UpdatedAt:        b.UpdatedAt,
	}, nil
}

func (s *badgeService) ListBadges(ctx context.Context, params domain.BadgeListParams) (*domain.PagedBadgesResult, error) {
	// Normalize pagination defaults
	if params.Page < 1 {
		params.Page = 1
	}
	if params.PageSize < 1 {
		params.PageSize = 20
	}
	if params.PageSize > 100 {
		params.PageSize = 100
	}

	badges, total, err := s.badgeRepo.List(ctx, params)
	if err != nil {
		return nil, domain.ErrInternal
	}

	data := make([]domain.BadgeResponse, 0, len(badges))
	for _, b := range badges {
		data = append(data, domain.BadgeResponse{
			BadgeId:          b.BadgeId,
			BadgeCode:        b.BadgeCode,
			BadgeName:        b.BadgeName,
			Description:      b.Description,
			IconUrl:          b.IconUrl,
			CriteriaType:     b.CriteriaType,
			CriteriaValue:    b.CriteriaValue,
			IsActive:         b.IsActive,
			CreatedByStaffId: b.CreatedByStaffId,
			UpdatedByStaffId: b.UpdatedByStaffId,
			CreatedAt:        b.CreatedAt,
			UpdatedAt:        b.UpdatedAt,
		})
	}

	return &domain.PagedBadgesResult{
		Data:     data,
		Total:    total,
		Page:     params.Page,
		PageSize: params.PageSize,
	}, nil
}
