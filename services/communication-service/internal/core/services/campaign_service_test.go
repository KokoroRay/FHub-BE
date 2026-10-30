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
	userAccount     *domain.CommunicationAccount
	userAccountErr  error
	staffAccount    *domain.CommunicationAccount
	staffAccountErr error

	saved     *domain.NotificationCampaign
	createErr error

	found   *domain.NotificationCampaign
	findErr error

	updateErr error

	listItems []*domain.NotificationCampaign
	listTotal int64
	listErr   error

	listStudentItems  []*ports.StudentBroadcastItemDto
	listStudentTotal  int64
	listStudentUnread int64
	listStudentErr    error

	studentDetail    *ports.StudentBroadcastDetailDto
	studentDetailErr error

	markReadErr  error
	markedReadID int64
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
func (r *campaignRepoStub) ListForStudent(_ context.Context, _ ports.StudentBroadcastFilter) ([]*ports.StudentBroadcastItemDto, int64, int64, error) {
	return r.listStudentItems, r.listStudentTotal, r.listStudentUnread, r.listStudentErr
}
func (r *campaignRepoStub) GetDetailForStudent(_ context.Context, _ int64, _ int64, _, _, _ *int64) (*ports.StudentBroadcastDetailDto, error) {
	return r.studentDetail, r.studentDetailErr
}
func (r *campaignRepoStub) MarkAsReadForStudent(_ context.Context, campaignID int64, _ int64) error {
	r.markedReadID = campaignID
	return r.markReadErr
}

// ─── Helpers ──────────────────────────────────────────────────────────────────

func staffAccount(id int64) *domain.CommunicationAccount {
	return &domain.CommunicationAccount{CommunicationAccountId: id, IsActive: true}
}

func userAccount(id int64) *domain.CommunicationAccount {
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

func TestCreateOfficialBroadcast_StudentActor_Forbidden(t *testing.T) {
	repo := &campaignRepoStub{userAccount: userAccount(20)}
	svc := NewCampaignService(repo)

	req := ports.CreateBroadcastReq{Title: "Hack Broadcast", Body: "Body", AudienceType: "ALL"}
	_, err := svc.CreateOfficialBroadcast(context.Background(), req, 5, "user")
	if !errors.Is(err, ErrForbiddenAction) {
		t.Errorf("expected ErrForbiddenAction for student actor (BR-39), got %v", err)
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
	repo := &campaignRepoStub{
		staffAccount: staffAccount(10),
		found:        publishedCampaign(1, 99),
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

func TestUpdateBroadcast_StudentActor_Forbidden(t *testing.T) {
	repo := &campaignRepoStub{userAccount: userAccount(20)}
	svc := NewCampaignService(repo)

	_, err := svc.UpdateBroadcast(context.Background(), 1, 5, "user", ports.UpdateBroadcastReq{Title: "Modified"})
	if !errors.Is(err, ErrForbiddenAction) {
		t.Errorf("expected ErrForbiddenAction for student actor (BR-39), got %v", err)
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
		found:        publishedCampaign(1, 99),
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

func TestDeleteOfficialBroadcast_StudentActor_Forbidden(t *testing.T) {
	repo := &campaignRepoStub{userAccount: userAccount(20)}
	svc := NewCampaignService(repo)

	err := svc.DeleteOfficialBroadcast(context.Background(), 1, 5, "user")
	if !errors.Is(err, ErrForbiddenAction) {
		t.Errorf("expected ErrForbiddenAction for student actor (BR-39), got %v", err)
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
		found:        publishedCampaign(1, 99),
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

// ─── Student Broadcasts Tests (UC19.1 & UC19.2) ───────────────────────────────

func TestListBroadcastsForStudent_Success(t *testing.T) {
	campusID := int64(1)
	items := []*ports.StudentBroadcastItemDto{
		{
			NotificationCampaignId: 101,
			Title:                  "Thông báo toàn trường",
			AudienceType:           "ALL",
			Status:                 "PUBLISHED",
			IsRead:                 false,
		},
		{
			NotificationCampaignId: 102,
			Title:                  "Thông báo Campus Hòa Lạc",
			AudienceType:           "CAMPUS",
			TargetCampusId:         &campusID,
			Status:                 "PUBLISHED",
			IsRead:                 true,
		},
	}

	repo := &campaignRepoStub{
		userAccount:       userAccount(25),
		listStudentItems:  items,
		listStudentTotal:  2,
		listStudentUnread: 1,
	}
	svc := NewCampaignService(repo)

	res, err := svc.ListBroadcastsForStudent(context.Background(), 5, ports.StudentBroadcastFilter{
		CampusID:   &campusID,
		PageNumber: 1,
		PageSize:   20,
	})
	if err != nil {
		t.Fatalf("unexpected error: %v", err)
	}
	if res.TotalCount != 2 {
		t.Errorf("expected TotalCount=2, got %d", res.TotalCount)
	}
	if res.UnreadCount != 1 {
		t.Errorf("expected UnreadCount=1, got %d", res.UnreadCount)
	}
	if len(res.Items) != 2 {
		t.Errorf("expected 2 items, got %d", len(res.Items))
	}
}

func TestListBroadcastsForStudent_InvalidUserID(t *testing.T) {
	repo := &campaignRepoStub{}
	svc := NewCampaignService(repo)

	_, err := svc.ListBroadcastsForStudent(context.Background(), 0, ports.StudentBroadcastFilter{})
	if !errors.Is(err, ErrBroadcastValidation) {
		t.Errorf("expected ErrBroadcastValidation, got %v", err)
	}
}

func TestGetBroadcastDetailForStudent_Success_AutoMarksAsRead(t *testing.T) {
	repo := &campaignRepoStub{
		userAccount: userAccount(25),
		studentDetail: &ports.StudentBroadcastDetailDto{
			NotificationCampaignId: 101,
			Title:                  "Thông báo Học vụ",
			Body:                   "Nội dung thông báo chi tiết",
			AudienceType:           "ALL",
			Status:                 "PUBLISHED",
			IsRead:                 false,
		},
	}
	svc := NewCampaignService(repo)

	detail, err := svc.GetBroadcastDetailForStudent(context.Background(), 101, 5, nil, nil, nil)
	if err != nil {
		t.Fatalf("unexpected error: %v", err)
	}
	if !detail.IsRead {
		t.Error("expected detail.IsRead to be automatically marked true on view (BR-41)")
	}
	if detail.ReadAt == nil {
		t.Error("expected detail.ReadAt to be populated on auto-read")
	}
	if repo.markedReadID != 101 {
		t.Errorf("expected MarkAsReadForStudent to be called for campaign 101, got %d", repo.markedReadID)
	}
}

func TestGetBroadcastDetailForStudent_IDOR_AudienceMismatch_ReturnsNotFound(t *testing.T) {
	repo := &campaignRepoStub{
		userAccount:      userAccount(25),
		studentDetailErr: gorm.ErrRecordNotFound,
	}
	svc := NewCampaignService(repo)

	campusID := int64(1)
	_, err := svc.GetBroadcastDetailForStudent(context.Background(), 999, 5, &campusID, nil, nil)
	if !errors.Is(err, ErrBroadcastNotFound) {
		t.Errorf("expected ErrBroadcastNotFound for IDOR / audience mismatch, got %v", err)
	}
}

func TestMarkBroadcastAsReadForStudent_Success(t *testing.T) {
	repo := &campaignRepoStub{
		userAccount: userAccount(25),
		studentDetail: &ports.StudentBroadcastDetailDto{
			NotificationCampaignId: 105,
			Title:                  "Broadcast 105",
			Status:                 "PUBLISHED",
		},
	}
	svc := NewCampaignService(repo)

	err := svc.MarkBroadcastAsReadForStudent(context.Background(), 105, 5)
	if err != nil {
		t.Fatalf("unexpected error: %v", err)
	}
	if repo.markedReadID != 105 {
		t.Errorf("expected markedReadID=105, got %d", repo.markedReadID)
	}
}
