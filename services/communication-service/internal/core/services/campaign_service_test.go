package services

import (
	"context"
	"errors"
	"testing"
	"time"

	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"gorm.io/gorm"
)

// ─── Stub Repository ──────────────────────────────────────────────────────────

type campaignRepoStub struct {
	userAccount    *domain.CommunicationAccount
	userAccountErr error
	staffAccount   *domain.CommunicationAccount
	staffAccountErr error

	saved     *domain.NotificationCampaign
	createErr error

	found   *domain.NotificationCampaign
	findErr error

	updateErr error

	listItems []*domain.NotificationCampaign
	listTotal int64
	listErr   error
}

func (r *campaignRepoStub) GetAccountByUserID(_ context.Context, _ int64) (*domain.CommunicationAccount, error) {
	return r.userAccount, r.userAccountErr
}
func (r *campaignRepoStub) GetAccountByStaffID(_ context.Context, _ int64) (*domain.CommunicationAccount, error) {
	return r.staffAccount, r.staffAccountErr
}
func (r *campaignRepoStub) Create(_ context.Context, campaign *domain.NotificationCampaign) error {
	if r.createErr != nil {
		return r.createErr
	}
	campaign.NotificationCampaignId = 1
	r.saved = campaign
	return nil
}
func (r *campaignRepoStub) GetByID(_ context.Context, _ int64) (*domain.NotificationCampaign, error) {
	return r.found, r.findErr
}
func (r *campaignRepoStub) Update(_ context.Context, campaign *domain.NotificationCampaign) error {
	r.saved = campaign
	return r.updateErr
}
func (r *campaignRepoStub) List(_ context.Context, _ ports.BroadcastFilter) ([]*domain.NotificationCampaign, int64, error) {
	return r.listItems, r.listTotal, r.listErr
}

// ─── Helpers ──────────────────────────────────────────────────────────────────

func staffAccount(id int64) *domain.CommunicationAccount {
	return &domain.CommunicationAccount{CommunicationAccountId: id, IsActive: true}
}

func publishedCampaign(id, ownerAccountID int64) *domain.NotificationCampaign {
	now := time.Now()
	return &domain.NotificationCampaign{
		NotificationCampaignId: id,
		CreatedByAccountId:     ownerAccountID,
		CampaignType:           "OFFICIAL_BROADCAST",
		Title:                  "Test Broadcast",
		Body:                   "Test body content",
		AudienceType:           "ALL",
		DeliveryChannels:       "IN_APP",
		Status:                 "PUBLISHED",
		SentAt:                 &now,
	}
}

// ─── CreateOfficialBroadcast Tests ────────────────────────────────────────────

func TestCreateOfficialBroadcast_Success_StaffActor(t *testing.T) {
	repo := &campaignRepoStub{staffAccount: staffAccount(10)}
	svc := NewCampaignService(repo)

	req := ports.CreateBroadcastReq{
		Title:        "Thông báo chính thức",
		Body:         "Nội dung thông báo",
		AudienceType: "ALL",
	}
	campaign, err := svc.CreateOfficialBroadcast(context.Background(), req, 4, "staff")
	if err != nil {
		t.Fatalf("unexpected error: %v", err)
	}
	if campaign.CreatedByAccountId != 10 {
		t.Errorf("expected CreatedByAccountId=10, got %d", campaign.CreatedByAccountId)
	}
	if campaign.Status != "PUBLISHED" {
		t.Errorf("expected Status=PUBLISHED, got %s", campaign.Status)
	}
	if campaign.CampaignType != "OFFICIAL_BROADCAST" {
		t.Errorf("expected CampaignType=OFFICIAL_BROADCAST, got %s", campaign.CampaignType)
	}
	if campaign.DeliveryChannels != "IN_APP" {
		t.Errorf("expected default DeliveryChannels=IN_APP, got %s", campaign.DeliveryChannels)
	}
	if campaign.SentAt == nil {
		t.Error("expected SentAt to be set on PUBLISHED broadcast")
	}
}

func TestCreateOfficialBroadcast_DefaultDeliveryChannels(t *testing.T) {
	repo := &campaignRepoStub{staffAccount: staffAccount(10)}
	svc := NewCampaignService(repo)

	req := ports.CreateBroadcastReq{
		Title:            "Test",
		Body:             "Body",
		AudienceType:     "ALL",
		DeliveryChannels: "", // để trống
	}
	campaign, err := svc.CreateOfficialBroadcast(context.Background(), req, 4, "staff")
	if err != nil {
		t.Fatal(err)
	}
	if campaign.DeliveryChannels != "IN_APP" {
		t.Errorf("expected IN_APP default, got %s", campaign.DeliveryChannels)
	}
}

func TestCreateOfficialBroadcast_ActorAccountNotFound(t *testing.T) {
	repo := &campaignRepoStub{staffAccount: nil, staffAccountErr: gorm.ErrRecordNotFound}
	svc := NewCampaignService(repo)

	_, err := svc.CreateOfficialBroadcast(context.Background(), ports.CreateBroadcastReq{}, 99, "staff")
	if !errors.Is(err, ErrActorAccountNotFound) {
		t.Errorf("expected ErrActorAccountNotFound, got %v", err)
	}
}

func TestCreateOfficialBroadcast_TitleTooShort(t *testing.T) {
	repo := &campaignRepoStub{staffAccount: staffAccount(10)}
	svc := NewCampaignService(repo)

	req := ports.CreateBroadcastReq{Title: "ab", Body: "Body", AudienceType: "ALL"}
	_, err := svc.CreateOfficialBroadcast(context.Background(), req, 4, "staff")
	if !errors.Is(err, ErrBroadcastValidation) {
		t.Errorf("expected ErrBroadcastValidation, got %v", err)
	}
}

func TestCreateOfficialBroadcast_TitleTooLong(t *testing.T) {
	repo := &campaignRepoStub{staffAccount: staffAccount(10)}
	svc := NewCampaignService(repo)

	longTitle := ""
	for i := 0; i < 301; i++ {
		longTitle += "a"
	}
	req := ports.CreateBroadcastReq{Title: longTitle, Body: "Body", AudienceType: "ALL"}
	_, err := svc.CreateOfficialBroadcast(context.Background(), req, 4, "staff")
	if !errors.Is(err, ErrBroadcastValidation) {
		t.Errorf("expected ErrBroadcastValidation, got %v", err)
	}
}

func TestCreateOfficialBroadcast_EmptyBody(t *testing.T) {
	repo := &campaignRepoStub{staffAccount: staffAccount(10)}
	svc := NewCampaignService(repo)

	req := ports.CreateBroadcastReq{Title: "Valid Title", Body: "", AudienceType: "ALL"}
	_, err := svc.CreateOfficialBroadcast(context.Background(), req, 4, "staff")
	if !errors.Is(err, ErrBroadcastValidation) {
		t.Errorf("expected ErrBroadcastValidation, got %v", err)
	}
}

func TestCreateOfficialBroadcast_InvalidAudienceType(t *testing.T) {
	repo := &campaignRepoStub{staffAccount: staffAccount(10)}
	svc := NewCampaignService(repo)

	req := ports.CreateBroadcastReq{Title: "Valid Title", Body: "Body", AudienceType: "INVALID"}
	_, err := svc.CreateOfficialBroadcast(context.Background(), req, 4, "staff")
	if !errors.Is(err, ErrBroadcastValidation) {
		t.Errorf("expected ErrBroadcastValidation, got %v", err)
	}
}

func TestCreateOfficialBroadcast_CampusAudienceMissingCampusId(t *testing.T) {
	repo := &campaignRepoStub{staffAccount: staffAccount(10)}
	svc := NewCampaignService(repo)

	req := ports.CreateBroadcastReq{Title: "Title", Body: "Body", AudienceType: "CAMPUS", TargetCampusID: nil}
	_, err := svc.CreateOfficialBroadcast(context.Background(), req, 4, "staff")
	if !errors.Is(err, ErrBroadcastValidation) {
		t.Errorf("expected ErrBroadcastValidation, got %v", err)
	}
}

func TestCreateOfficialBroadcast_MajorAudienceMissingMajorId(t *testing.T) {
	repo := &campaignRepoStub{staffAccount: staffAccount(10)}
	svc := NewCampaignService(repo)

	req := ports.CreateBroadcastReq{Title: "Title", Body: "Body", AudienceType: "MAJOR", TargetMajorID: nil}
	_, err := svc.CreateOfficialBroadcast(context.Background(), req, 4, "staff")
	if !errors.Is(err, ErrBroadcastValidation) {
		t.Errorf("expected ErrBroadcastValidation, got %v", err)
	}
}

func TestCreateOfficialBroadcast_SpecializationAudienceMissingSpecId(t *testing.T) {
	repo := &campaignRepoStub{staffAccount: staffAccount(10)}
	svc := NewCampaignService(repo)

	specID := int64(41)
	_ = specID
	req := ports.CreateBroadcastReq{Title: "Title", Body: "Body", AudienceType: "SPECIALIZATION", TargetSpecializationID: nil}
	_, err := svc.CreateOfficialBroadcast(context.Background(), req, 4, "staff")
	if !errors.Is(err, ErrBroadcastValidation) {
		t.Errorf("expected ErrBroadcastValidation, got %v", err)
	}
}

func TestCreateOfficialBroadcast_WithCampusFilter_Success(t *testing.T) {
	repo := &campaignRepoStub{staffAccount: staffAccount(10)}
	svc := NewCampaignService(repo)

	campusID := int64(2)
	req := ports.CreateBroadcastReq{
		Title:          "Campus Broadcast",
		Body:           "Body",
		AudienceType:   "CAMPUS",
		TargetCampusID: &campusID,
	}
	campaign, err := svc.CreateOfficialBroadcast(context.Background(), req, 4, "staff")
	if err != nil {
		t.Fatalf("unexpected error: %v", err)
	}
	if campaign.TargetCampusId == nil || *campaign.TargetCampusId != 2 {
		t.Error("TargetCampusId was not set correctly")
	}
	if campaign.AudienceType != "CAMPUS" {
		t.Errorf("expected CAMPUS, got %s", campaign.AudienceType)
	}
}

// ─── ListBroadcasts Tests ─────────────────────────────────────────────────────

func TestListBroadcasts_Success(t *testing.T) {
	campaign1 := publishedCampaign(1, 10)
	campaign2 := publishedCampaign(2, 10)
	repo := &campaignRepoStub{
		staffAccount: staffAccount(10),
		listItems:    []*domain.NotificationCampaign{campaign1, campaign2},
		listTotal:    2,
	}
	svc := NewCampaignService(repo)

	result, err := svc.ListBroadcasts(context.Background(), 4, "staff", ports.BroadcastFilter{PageNumber: 1, PageSize: 20})
	if err != nil {
		t.Fatalf("unexpected error: %v", err)
	}
	if result.TotalCount != 2 {
		t.Errorf("expected TotalCount=2, got %d", result.TotalCount)
	}
	if len(result.Items) != 2 {
		t.Errorf("expected 2 items, got %d", len(result.Items))
	}
}

func TestListBroadcasts_AccountNotFound(t *testing.T) {
	repo := &campaignRepoStub{staffAccountErr: gorm.ErrRecordNotFound}
	svc := NewCampaignService(repo)

	_, err := svc.ListBroadcasts(context.Background(), 99, "staff", ports.BroadcastFilter{})
	if !errors.Is(err, ErrActorAccountNotFound) {
		t.Errorf("expected ErrActorAccountNotFound, got %v", err)
	}
}

func TestListBroadcasts_DefaultPagination(t *testing.T) {
	repo := &campaignRepoStub{
		staffAccount: staffAccount(10),
		listItems:    []*domain.NotificationCampaign{},
		listTotal:    0,
	}
	svc := NewCampaignService(repo)

	// PageNumber=0, PageSize=0 → phải được chuẩn hoá thành 1 và 20
	result, err := svc.ListBroadcasts(context.Background(), 4, "staff", ports.BroadcastFilter{PageNumber: 0, PageSize: 0})
	if err != nil {
		t.Fatal(err)
	}
	if result.PageNumber != 1 {
		t.Errorf("expected PageNumber=1, got %d", result.PageNumber)
	}
	if result.PageSize != 20 {
		t.Errorf("expected PageSize=20, got %d", result.PageSize)
	}
}

// ─── GetBroadcastDetail Tests ─────────────────────────────────────────────────

func TestGetBroadcastDetail_Success(t *testing.T) {
	repo := &campaignRepoStub{
		staffAccount: staffAccount(10),
		found:        publishedCampaign(1, 10),
	}
	svc := NewCampaignService(repo)

	campaign, err := svc.GetBroadcastDetail(context.Background(), 1, 4, "staff")
	if err != nil {
		t.Fatalf("unexpected error: %v", err)
	}
	if campaign.NotificationCampaignId != 1 {
		t.Errorf("expected campaignID=1, got %d", campaign.NotificationCampaignId)
	}
}

func TestGetBroadcastDetail_NotFound(t *testing.T) {
	repo := &campaignRepoStub{
		staffAccount: staffAccount(10),
		findErr:      gorm.ErrRecordNotFound,
	}
	svc := NewCampaignService(repo)

	_, err := svc.GetBroadcastDetail(context.Background(), 999, 4, "staff")
	if !errors.Is(err, ErrBroadcastNotFound) {
		t.Errorf("expected ErrBroadcastNotFound, got %v", err)
	}
}

func TestGetBroadcastDetail_IDORAttack_ReturnsNotFound(t *testing.T) {
	// Actor account = 10, nhưng broadcast thuộc về account 99
	repo := &campaignRepoStub{
		staffAccount: staffAccount(10),
		found:        publishedCampaign(1, 99), // chủ sở hữu khác
	}
	svc := NewCampaignService(repo)

	_, err := svc.GetBroadcastDetail(context.Background(), 1, 4, "staff")
	if !errors.Is(err, ErrBroadcastNotFound) {
		t.Errorf("expected ErrBroadcastNotFound (IDOR guard), got %v", err)
	}
}

func TestGetBroadcastDetail_DeletedReturnsNotFound(t *testing.T) {
	deleted := publishedCampaign(1, 10)
	deleted.Status = "DELETED"
	repo := &campaignRepoStub{
		staffAccount: staffAccount(10),
		found:        deleted,
	}
	svc := NewCampaignService(repo)

	_, err := svc.GetBroadcastDetail(context.Background(), 1, 4, "staff")
	if !errors.Is(err, ErrBroadcastNotFound) {
		t.Errorf("expected ErrBroadcastNotFound for DELETED, got %v", err)
	}
}

// ─── UpdateBroadcast Tests ────────────────────────────────────────────────────

func TestUpdateBroadcast_Success_TitleAndBody(t *testing.T) {
	repo := &campaignRepoStub{
		staffAccount: staffAccount(10),
		found:        publishedCampaign(1, 10),
	}
	svc := NewCampaignService(repo)

	newStatus := "DRAFT"
	req := ports.UpdateBroadcastReq{Title: "New Title", Body: "New body", Status: &newStatus}
	campaign, err := svc.UpdateBroadcast(context.Background(), 1, 4, "staff", req)
	if err != nil {
		t.Fatalf("unexpected error: %v", err)
	}
	if campaign.Title != "New Title" {
		t.Errorf("expected title updated, got %s", campaign.Title)
	}
	if campaign.Status != "DRAFT" {
		t.Errorf("expected status DRAFT, got %s", campaign.Status)
	}
}

func TestUpdateBroadcast_NotFound(t *testing.T) {
	repo := &campaignRepoStub{
		staffAccount: staffAccount(10),
		findErr:      gorm.ErrRecordNotFound,
	}
	svc := NewCampaignService(repo)

	_, err := svc.UpdateBroadcast(context.Background(), 999, 4, "staff", ports.UpdateBroadcastReq{})
	if !errors.Is(err, ErrBroadcastNotFound) {
		t.Errorf("expected ErrBroadcastNotFound, got %v", err)
	}
}

func TestUpdateBroadcast_AlreadyDeleted(t *testing.T) {
	deleted := publishedCampaign(1, 10)
	deleted.Status = "DELETED"
	repo := &campaignRepoStub{
		staffAccount: staffAccount(10),
		found:        deleted,
	}
	svc := NewCampaignService(repo)

	_, err := svc.UpdateBroadcast(context.Background(), 1, 4, "staff", ports.UpdateBroadcastReq{})
	if !errors.Is(err, ErrBroadcastAlreadyDeleted) {
		t.Errorf("expected ErrBroadcastAlreadyDeleted, got %v", err)
	}
}

func TestUpdateBroadcast_InvalidStatus_DELETED(t *testing.T) {
	repo := &campaignRepoStub{
		staffAccount: staffAccount(10),
		found:        publishedCampaign(1, 10),
	}
	svc := NewCampaignService(repo)

	deletedStatus := "DELETED"
	req := ports.UpdateBroadcastReq{Status: &deletedStatus}
	_, err := svc.UpdateBroadcast(context.Background(), 1, 4, "staff", req)
	if !errors.Is(err, ErrInvalidStatusTransition) {
		t.Errorf("expected ErrInvalidStatusTransition, got %v", err)
	}
}

func TestUpdateBroadcast_InvalidAudienceType(t *testing.T) {
	repo := &campaignRepoStub{
		staffAccount: staffAccount(10),
		found:        publishedCampaign(1, 10),
	}
	svc := NewCampaignService(repo)

	req := ports.UpdateBroadcastReq{AudienceType: "UNKNOWN"}
	_, err := svc.UpdateBroadcast(context.Background(), 1, 4, "staff", req)
	if !errors.Is(err, ErrBroadcastValidation) {
		t.Errorf("expected ErrBroadcastValidation, got %v", err)
	}
}

func TestUpdateBroadcast_CampusWithoutCampusId(t *testing.T) {
	repo := &campaignRepoStub{
		staffAccount: staffAccount(10),
		found:        publishedCampaign(1, 10),
	}
	svc := NewCampaignService(repo)

	req := ports.UpdateBroadcastReq{AudienceType: "CAMPUS", TargetCampusID: nil}
	_, err := svc.UpdateBroadcast(context.Background(), 1, 4, "staff", req)
	if !errors.Is(err, ErrBroadcastValidation) {
		t.Errorf("expected ErrBroadcastValidation for CAMPUS missing campusId, got %v", err)
	}
}

func TestUpdateBroadcast_IDORAttack_ReturnsNotFound(t *testing.T) {
	repo := &campaignRepoStub{
		staffAccount: staffAccount(10),
		found:        publishedCampaign(1, 99), // chủ sở hữu khác
	}
	svc := NewCampaignService(repo)

	_, err := svc.UpdateBroadcast(context.Background(), 1, 4, "staff", ports.UpdateBroadcastReq{})
	if !errors.Is(err, ErrBroadcastNotFound) {
		t.Errorf("expected ErrBroadcastNotFound (IDOR guard), got %v", err)
	}
}

// ─── DeleteOfficialBroadcast Tests ────────────────────────────────────────────

func TestDeleteOfficialBroadcast_Success(t *testing.T) {
	repo := &campaignRepoStub{
		staffAccount: staffAccount(10),
		found:        publishedCampaign(1, 10),
	}
	svc := NewCampaignService(repo)

	err := svc.DeleteOfficialBroadcast(context.Background(), 1, 4, "staff")
	if err != nil {
		t.Fatalf("unexpected error: %v", err)
	}
	if repo.saved == nil || repo.saved.Status != "DELETED" {
		t.Error("expected Status to be set to DELETED after delete")
	}
}

func TestDeleteOfficialBroadcast_NotFound(t *testing.T) {
	repo := &campaignRepoStub{
		staffAccount: staffAccount(10),
		findErr:      gorm.ErrRecordNotFound,
	}
	svc := NewCampaignService(repo)

	err := svc.DeleteOfficialBroadcast(context.Background(), 999, 4, "staff")
	if !errors.Is(err, ErrBroadcastNotFound) {
		t.Errorf("expected ErrBroadcastNotFound, got %v", err)
	}
}

func TestDeleteOfficialBroadcast_AlreadyDeleted(t *testing.T) {
	deleted := publishedCampaign(1, 10)
	deleted.Status = "DELETED"
	repo := &campaignRepoStub{
		staffAccount: staffAccount(10),
		found:        deleted,
	}
	svc := NewCampaignService(repo)

	err := svc.DeleteOfficialBroadcast(context.Background(), 1, 4, "staff")
	if !errors.Is(err, ErrBroadcastAlreadyDeleted) {
		t.Errorf("expected ErrBroadcastAlreadyDeleted, got %v", err)
	}
}

func TestDeleteOfficialBroadcast_IDORAttack_ReturnsNotFound(t *testing.T) {
	repo := &campaignRepoStub{
		staffAccount: staffAccount(10),
		found:        publishedCampaign(1, 99), // chủ sở hữu khác
	}
	svc := NewCampaignService(repo)

	err := svc.DeleteOfficialBroadcast(context.Background(), 1, 4, "staff")
	if !errors.Is(err, ErrBroadcastNotFound) {
		t.Errorf("expected ErrBroadcastNotFound (IDOR guard), got %v", err)
	}
}

func TestDeleteOfficialBroadcast_ActorAccountNotFound(t *testing.T) {
	repo := &campaignRepoStub{staffAccountErr: gorm.ErrRecordNotFound}
	svc := NewCampaignService(repo)

	err := svc.DeleteOfficialBroadcast(context.Background(), 1, 99, "staff")
	if !errors.Is(err, ErrActorAccountNotFound) {
		t.Errorf("expected ErrActorAccountNotFound, got %v", err)
	}
}
