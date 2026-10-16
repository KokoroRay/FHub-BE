package services

import (
	"context"
	"errors"

	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
)

type campaignService struct {
	repo ports.ICampaignRepository
}

func NewCampaignService(repo ports.ICampaignRepository) ports.ICampaignService {
	return &campaignService{repo: repo}
}

func (s *campaignService) CreateOfficialBroadcast(ctx context.Context, req ports.CreateBroadcastReq, userId int64) (*domain.NotificationCampaign, error) {
	campaign := &domain.NotificationCampaign{
		CreatedByAccountId:     userId,
		CampaignType:           "OFFICIAL_BROADCAST",
		Title:                  req.Title,
		Body:                   req.Body,
		AudienceType:           req.AudienceType,
		TargetCampusId:         req.TargetCampusID,
		TargetMajorId:          req.TargetMajorID,
		TargetSpecializationId: req.TargetSpecializationID,
		DeliveryChannels:       req.DeliveryChannels,
		Status:                 "PUBLISHED",
	}

	if err := s.repo.Create(ctx, campaign); err != nil {
		return nil, err
	}

	return campaign, nil
}

func (s *campaignService) DeleteOfficialBroadcast(ctx context.Context, id int64, userId int64) error {
	campaign, err := s.repo.GetByID(ctx, id)
	if err != nil {
		return err
	}

	if campaign.CreatedByAccountId != userId {
		return errors.New("forbidden")
	}

	if campaign.Status == "DELETED" {
		return errors.New("already deleted")
	}

	campaign.Status = "DELETED"
	return s.repo.Update(ctx, campaign)
}
