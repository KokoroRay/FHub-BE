package ports

import (
	"context"
	"github.com/fhub/communication-service/internal/core/domain"
)

type ICampaignRepository interface {
	Create(ctx context.Context, campaign *domain.NotificationCampaign) error
	GetByID(ctx context.Context, id int64) (*domain.NotificationCampaign, error)
	Update(ctx context.Context, campaign *domain.NotificationCampaign) error
}

type ICampaignService interface {
	CreateOfficialBroadcast(ctx context.Context, req CreateBroadcastReq, userId int64) (*domain.NotificationCampaign, error)
	DeleteOfficialBroadcast(ctx context.Context, id int64, userId int64) error
}

type CreateBroadcastReq struct {
	Title                  string  `json:"title"`
	Body                   string  `json:"body"`
	AudienceType           string  `json:"audienceType"`
	TargetCampusID         *int64  `json:"targetCampusId"`
	TargetMajorID          *int64  `json:"targetMajorId"`
	TargetSpecializationID *int64  `json:"targetSpecializationId"`
	DeliveryChannels       string  `json:"deliveryChannels"`
}
