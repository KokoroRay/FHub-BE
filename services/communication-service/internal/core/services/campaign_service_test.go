package services

import (
	"context"
	"encoding/json"
	"testing"

	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
)

type campaignRepositoryStub struct {
	saved *domain.NotificationCampaign
}

func (r *campaignRepositoryStub) Create(_ context.Context, campaign *domain.NotificationCampaign) error {
	r.saved = campaign
	return nil
}

func (r *campaignRepositoryStub) GetByID(context.Context, int64) (*domain.NotificationCampaign, error) {
	return r.saved, nil
}

func (r *campaignRepositoryStub) Update(context.Context, *domain.NotificationCampaign) error {
	return nil
}

func TestCreateBroadcastPreservesTargetSpecialization(t *testing.T) {
	var req ports.CreateBroadcastReq
	if err := json.Unmarshal([]byte(`{"title":"Test","targetSpecializationId":41}`), &req); err != nil {
		t.Fatal(err)
	}
	repo := &campaignRepositoryStub{}
	_, err := NewCampaignService(repo).CreateOfficialBroadcast(context.Background(), req, 1)
	if err != nil {
		t.Fatal(err)
	}
	if repo.saved.TargetSpecializationId == nil || *repo.saved.TargetSpecializationId != 41 {
		t.Fatal("targetSpecializationId was lost between the request and persisted campaign")
	}
}
