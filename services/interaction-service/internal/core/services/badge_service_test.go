package services_test

import (
	"context"
	"strings"
	"testing"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"github.com/fhub/interaction-service/internal/core/services"
)

// MockBadgeRepo
type MockBadgeRepo struct {
	badgesByCode map[string]*domain.Badge
	badgesById   map[int64]*domain.Badge
	allBadges    []domain.Badge
	createErr    error
}

func (m *MockBadgeRepo) GetById(ctx context.Context, badgeId int64) (*domain.Badge, error) {
	if b, ok := m.badgesById[badgeId]; ok {
		return b, nil
	}
	return nil, nil
}

func (m *MockBadgeRepo) GetByCode(ctx context.Context, badgeCode string) (*domain.Badge, error) {
	if b, ok := m.badgesByCode[badgeCode]; ok {
		return b, nil
	}
	return nil, nil
}

func (m *MockBadgeRepo) List(ctx context.Context, params domain.BadgeListParams) ([]domain.Badge, int64, error) {
	var result []domain.Badge
	for _, b := range m.allBadges {
		if params.IsActive != nil && b.IsActive != *params.IsActive {
			continue
		}
		if params.CriteriaType != "" && strings.ToUpper(b.CriteriaType) != strings.ToUpper(params.CriteriaType) {
			continue
		}
		if params.Keyword != "" {
			kw := strings.ToLower(params.Keyword)
			if !strings.Contains(strings.ToLower(b.BadgeCode), kw) &&
				!strings.Contains(strings.ToLower(b.BadgeName), kw) {
				continue
			}
		}
		result = append(result, b)
	}
	total := int64(len(result))
	page := params.Page
	if page < 1 {
		page = 1
	}
	pageSize := params.PageSize
	if pageSize < 1 {
		pageSize = 20
	}
	start := (page - 1) * pageSize
	if start > len(result) {
		return []domain.Badge{}, total, nil
	}
	end := start + pageSize
	if end > len(result) {
		end = len(result)
	}
	return result[start:end], total, nil
}

func (m *MockBadgeRepo) ListActive(ctx context.Context) ([]domain.Badge, error) {
	active := true
	badges, _, err := m.List(ctx, domain.BadgeListParams{IsActive: &active})
	return badges, err
}

func (m *MockBadgeRepo) Create(ctx context.Context, badge *domain.Badge) error {
	if m.createErr != nil {
		return m.createErr
	}
	if badge.BadgeId <= 0 {
		badge.BadgeId = int64(len(m.allBadges) + 1)
	}
	m.allBadges = append(m.allBadges, *badge)
	m.badgesByCode[badge.BadgeCode] = badge
	m.badgesById[badge.BadgeId] = badge
	return nil
}

func (m *MockBadgeRepo) Update(ctx context.Context, badge *domain.Badge) error {
	m.badgesByCode[badge.BadgeCode] = badge
	m.badgesById[badge.BadgeId] = badge
	for i, b := range m.allBadges {
		if b.BadgeId == badge.BadgeId {
			m.allBadges[i] = *badge
			break
		}
	}
	return nil
}

func (m *MockBadgeRepo) Delete(ctx context.Context, badgeId int64) error {
	for i, b := range m.allBadges {
		if b.BadgeId == badgeId {
			m.allBadges = append(m.allBadges[:i], m.allBadges[i+1:]...)
			delete(m.badgesById, badgeId)
			delete(m.badgesByCode, b.BadgeCode)
			return nil
		}
	}
	return domain.ErrNotFound
}

// MockUserBadgeRepo
type MockUserBadgeRepo struct {
	userBadges []*domain.UserBadge
	createErr  error
}

func (m *MockUserBadgeRepo) Create(ctx context.Context, ub *domain.UserBadge) error {
	if m.createErr != nil {
		return m.createErr
	}
	ub.UserBadgeId = int64(len(m.userBadges) + 1)
	m.userBadges = append(m.userBadges, ub)
	return nil
}

func (m *MockUserBadgeRepo) GetById(ctx context.Context, userBadgeId int64) (*domain.UserBadge, error) {
	for _, ub := range m.userBadges {
		if ub.UserBadgeId == userBadgeId {
			return ub, nil
		}
	}
	return nil, nil
}

func (m *MockUserBadgeRepo) GetByAccountAndBadge(ctx context.Context, accountId int64, badgeId int64) (*domain.UserBadge, error) {
	for _, ub := range m.userBadges {
		if ub.EngagementAccountId == accountId && ub.BadgeId == badgeId {
			return ub, nil
		}
	}
	return nil, nil
}

func (m *MockUserBadgeRepo) ListActiveByAccountId(ctx context.Context, accountId int64) ([]domain.UserBadge, error) {
	var active []domain.UserBadge
	for _, ub := range m.userBadges {
		if ub.EngagementAccountId == accountId && ub.RevokedAt == nil {
			active = append(active, *ub)
		}
	}
	return active, nil
}

func (m *MockUserBadgeRepo) Revoke(ctx context.Context, userBadgeId int64, revokedAt time.Time) error {
	for _, ub := range m.userBadges {
		if ub.UserBadgeId == userBadgeId {
			ub.RevokedAt = &revokedAt
			return nil
		}
	}
	return domain.ErrNotFound
}

func (m *MockUserBadgeRepo) CountByBadgeId(ctx context.Context, badgeId int64) (int64, error) {
	var count int64
	for _, ub := range m.userBadges {
		if ub.BadgeId == badgeId {
			count++
		}
	}
	return count, nil
}

func setupBadgeTest() (
	*MockBadgeRepo,
	*MockUserBadgeRepo,
	*MockRepAccountRepo,
	ports.IBadgeService,
) {
	badgeRepo := &MockBadgeRepo{
		badgesByCode: make(map[string]*domain.Badge),
		badgesById:   make(map[int64]*domain.Badge),
	}
	ubRepo := &MockUserBadgeRepo{}
	accountRepo := &MockRepAccountRepo{
		accountsByUserId: make(map[int64]*domain.EngagementAccount),
		accountsById:     make(map[int64]*domain.EngagementAccount),
	}

	// Seed 2 badges
	bronzeBadge := &domain.Badge{
		BadgeId:       1,
		BadgeCode:     "KARMA_BRONZE",
		BadgeName:     "Bronze Contributor",
		CriteriaType:  "KARMA_THRESHOLD",
		CriteriaValue: 50,
		IsActive:      true,
	}
	badgeRepo.badgesByCode[bronzeBadge.BadgeCode] = bronzeBadge
	badgeRepo.badgesById[bronzeBadge.BadgeId] = bronzeBadge
	badgeRepo.allBadges = append(badgeRepo.allBadges, *bronzeBadge)

	silverBadge := &domain.Badge{
		BadgeId:       2,
		BadgeCode:     "KARMA_SILVER",
		BadgeName:     "Silver Contributor",
		CriteriaType:  "KARMA_THRESHOLD",
		CriteriaValue: 200,
		IsActive:      true,
	}
	badgeRepo.badgesByCode[silverBadge.BadgeCode] = silverBadge
	badgeRepo.badgesById[silverBadge.BadgeId] = silverBadge
	badgeRepo.allBadges = append(badgeRepo.allBadges, *silverBadge)

	inactiveBadge := &domain.Badge{
		BadgeId:       3,
		BadgeCode:     "INACTIVE_BADGE",
		BadgeName:     "Inactive Badge",
		CriteriaType:  "MANUAL_AWARD",
		CriteriaValue: 0,
		IsActive:      false,
	}
	badgeRepo.badgesByCode[inactiveBadge.BadgeCode] = inactiveBadge
	badgeRepo.badgesById[inactiveBadge.BadgeId] = inactiveBadge
	badgeRepo.allBadges = append(badgeRepo.allBadges, *inactiveBadge)

	service := services.NewBadgeService(badgeRepo, ubRepo, accountRepo)
	return badgeRepo, ubRepo, accountRepo, service
}

func TestEvaluateAndAward_AwardEarned(t *testing.T) {
	_, _, accountRepo, service := setupBadgeTest()
	ctx := context.Background()

	// Seed user with 75 Karma (qualifies for Bronze 50, but not Silver 200)
	accountRepo.accountsByUserId[10] = &domain.EngagementAccount{
		EngagementAccountId: 10,
		UserId:              10,
		ReputationScore:     75,
		IsActive:            true,
	}
	accountRepo.accountsById[10] = accountRepo.accountsByUserId[10]

	result, err := service.EvaluateAndAward(ctx, 10)
	if err != nil {
		t.Fatalf("expected success, got error: %v", err)
	}

	if len(result.NewBadgesAwarded) != 1 {
		t.Fatalf("expected 1 new badge awarded, got %d", len(result.NewBadgesAwarded))
	}
	if result.NewBadgesAwarded[0].BadgeCode != "KARMA_BRONZE" {
		t.Errorf("expected KARMA_BRONZE, got %s", result.NewBadgesAwarded[0].BadgeCode)
	}

	// Re-evaluating should NOT award duplicate
	result2, err := service.EvaluateAndAward(ctx, 10)
	if err != nil {
		t.Fatalf("expected success on second eval, got error: %v", err)
	}
	if len(result2.NewBadgesAwarded) != 0 {
		t.Errorf("expected 0 new badges on second eval, got %d", len(result2.NewBadgesAwarded))
	}
}

func TestEvaluateAndAward_EdgeCases(t *testing.T) {
	_, _, accountRepo, service := setupBadgeTest()
	ctx := context.Background()

	// Invalid userId
	_, err := service.EvaluateAndAward(ctx, 0)
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput, got %v", err)
	}

	// Deactivated account
	accountRepo.accountsByUserId[99] = &domain.EngagementAccount{
		EngagementAccountId: 99,
		UserId:              99,
		ReputationScore:     100,
		IsActive:            false,
	}
	accountRepo.accountsById[99] = accountRepo.accountsByUserId[99]

	_, err = service.EvaluateAndAward(ctx, 99)
	if err != domain.ErrAccountDeactivated {
		t.Errorf("expected ErrAccountDeactivated, got %v", err)
	}
}

func TestEvaluateAndAward_NotEligible(t *testing.T) {
	_, _, accountRepo, service := setupBadgeTest()
	ctx := context.Background()

	// Seed user with only 20 Karma (requires 50 for Bronze)
	accountRepo.accountsByUserId[20] = &domain.EngagementAccount{
		EngagementAccountId: 20,
		UserId:              20,
		ReputationScore:     20,
		IsActive:            true,
	}
	accountRepo.accountsById[20] = accountRepo.accountsByUserId[20]

	result, err := service.EvaluateAndAward(ctx, 20)
	if err != nil {
		t.Fatalf("expected success, got error: %v", err)
	}
	if len(result.NewBadgesAwarded) != 0 {
		t.Errorf("expected 0 badges, got %d", len(result.NewBadgesAwarded))
	}
}

func TestAwardManual_SuccessAndDuplicate(t *testing.T) {
	_, _, _, service := setupBadgeTest()
	ctx := context.Background()

	reason := "Outstanding academic contribution"
	req := domain.AwardBadgeRequest{
		UserId:      30,
		BadgeCode:   "KARMA_SILVER",
		AwardReason: &reason,
	}

	ub, err := service.AwardManual(ctx, 1, req)
	if err != nil {
		t.Fatalf("expected success, got error: %v", err)
	}
	if ub.BadgeCode != "KARMA_SILVER" || ub.UserId != 30 {
		t.Errorf("unexpected awarded badge: %+v", ub)
	}

	// Attempting to award again should return ErrBadgeAlreadyAwarded
	_, err = service.AwardManual(ctx, 1, req)
	if err != domain.ErrBadgeAlreadyAwarded {
		t.Errorf("expected ErrBadgeAlreadyAwarded, got %v", err)
	}
}

func TestAwardManual_EdgeCases(t *testing.T) {
	_, _, accountRepo, service := setupBadgeTest()
	ctx := context.Background()

	// Invalid input
	_, err := service.AwardManual(ctx, 1, domain.AwardBadgeRequest{
		UserId:    0,
		BadgeCode: "KARMA_BRONZE",
	})
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput, got %v", err)
	}

	// Badge not found
	_, err = service.AwardManual(ctx, 1, domain.AwardBadgeRequest{
		UserId:    1,
		BadgeCode: "UNKNOWN",
	})
	if err != domain.ErrBadgeNotFound {
		t.Errorf("expected ErrBadgeNotFound, got %v", err)
	}

	// Inactive badge
	_, err = service.AwardManual(ctx, 1, domain.AwardBadgeRequest{
		UserId:    1,
		BadgeCode: "INACTIVE_BADGE",
	})
	if err != domain.ErrBadgeInactive {
		t.Errorf("expected ErrBadgeInactive, got %v", err)
	}

	// Deactivated account
	accountRepo.accountsByUserId[88] = &domain.EngagementAccount{
		EngagementAccountId: 88,
		UserId:              88,
		IsActive:            false,
	}
	accountRepo.accountsById[88] = accountRepo.accountsByUserId[88]

	_, err = service.AwardManual(ctx, 1, domain.AwardBadgeRequest{
		UserId:    88,
		BadgeCode: "KARMA_BRONZE",
	})
	if err != domain.ErrAccountDeactivated {
		t.Errorf("expected ErrAccountDeactivated, got %v", err)
	}
}

func TestRevokeBadge_SuccessAndErrors(t *testing.T) {
	_, _, _, service := setupBadgeTest()
	ctx := context.Background()

	// Invalid input
	err := service.RevokeBadge(ctx, 1, domain.RevokeBadgeRequest{UserBadgeId: 0})
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput, got %v", err)
	}

	// Award first
	req := domain.AwardBadgeRequest{
		UserId:    40,
		BadgeCode: "KARMA_BRONZE",
	}
	ub, err := service.AwardManual(ctx, 1, req)
	if err != nil {
		t.Fatalf("failed to setup badge award: %v", err)
	}

	// Revoke
	revokeReason := "Revoked due to policy violation"
	err = service.RevokeBadge(ctx, 1, domain.RevokeBadgeRequest{
		UserBadgeId: ub.UserBadgeId,
		Reason:      &revokeReason,
	})
	if err != nil {
		t.Fatalf("expected success revoking badge, got: %v", err)
	}

	// Revoking again should return ErrBadgeNotAwarded
	err = service.RevokeBadge(ctx, 1, domain.RevokeBadgeRequest{
		UserBadgeId: ub.UserBadgeId,
	})
	if err != domain.ErrBadgeNotAwarded {
		t.Errorf("expected ErrBadgeNotAwarded on re-revoke, got: %v", err)
	}
}

func TestGetUserBadges(t *testing.T) {
	_, _, _, service := setupBadgeTest()
	ctx := context.Background()

	// Invalid user ID
	_, err := service.GetUserBadges(ctx, 0)
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput, got %v", err)
	}

	// User without badges
	badges, err := service.GetUserBadges(ctx, 999)
	if err != nil {
		t.Fatalf("expected success, got %v", err)
	}
	if len(badges) != 0 {
		t.Errorf("expected 0 badges, got %d", len(badges))
	}

	// Award badge to user 50
	_, err = service.AwardManual(ctx, 1, domain.AwardBadgeRequest{
		UserId:    50,
		BadgeCode: "KARMA_BRONZE",
	})
	if err != nil {
		t.Fatalf("failed to award: %v", err)
	}

	badges, err = service.GetUserBadges(ctx, 50)
	if err != nil {
		t.Fatalf("expected success, got %v", err)
	}
	if len(badges) != 1 {
		t.Fatalf("expected 1 badge, got %d", len(badges))
	}
}

func TestCreateAndListBadges(t *testing.T) {
	_, _, _, service := setupBadgeTest()
	ctx := context.Background()

	// Invalid input: empty
	_, err := service.CreateBadge(ctx, domain.CreateBadgeRequest{})
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput, got %v", err)
	}

	// Invalid input: zero criteria value
	_, err = service.CreateBadge(ctx, domain.CreateBadgeRequest{
		BadgeCode:     "TEST",
		BadgeName:     "Test",
		CriteriaType:  "KARMA_THRESHOLD",
		CriteriaValue: 0,
	})
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput for zero criteria value, got %v", err)
	}

	// Negative criteria value
	_, err = service.CreateBadge(ctx, domain.CreateBadgeRequest{
		BadgeCode:     "TEST",
		BadgeName:     "Test",
		CriteriaType:  "KARMA_THRESHOLD",
		CriteriaValue: -5,
	})
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput for negative criteria, got %v", err)
	}

	// Duplicate code -> ErrBadgeAlreadyExists
	_, err = service.CreateBadge(ctx, domain.CreateBadgeRequest{
		BadgeCode:     "KARMA_BRONZE",
		BadgeName:     "Duplicate",
		CriteriaType:  "KARMA_THRESHOLD",
		CriteriaValue: 50,
	})
	if err != domain.ErrBadgeAlreadyExists {
		t.Errorf("expected ErrBadgeAlreadyExists for duplicate badge, got %v", err)
	}

	desc := "Awarded to verified FPT mentors"
	staffId := int64(999)
	newBadge, err := service.CreateBadge(ctx, domain.CreateBadgeRequest{
		BadgeCode:        "MENTOR_BADGE",
		BadgeName:        "FPT Mentor",
		Description:      &desc,
		CriteriaType:     "MANUAL_AWARD",
		CriteriaValue:    1,
		CreatedByStaffId: &staffId,
	})
	if err != nil {
		t.Fatalf("expected success creating badge, got: %v", err)
	}
	if newBadge.BadgeCode != "MENTOR_BADGE" {
		t.Errorf("expected MENTOR_BADGE, got %s", newBadge.BadgeCode)
	}
	if newBadge.CreatedByStaffId == nil || *newBadge.CreatedByStaffId != staffId {
		t.Errorf("expected CreatedByStaffId=%d, got %v", staffId, newBadge.CreatedByStaffId)
	}

	result, err := service.ListBadges(ctx, domain.BadgeListParams{})
	if err != nil {
		t.Fatalf("expected success listing badges, got: %v", err)
	}
	if result.Total != 4 { // 2 seeded active + 1 seeded inactive + 1 newly created
		t.Errorf("expected 4 total badges, got %d", result.Total)
	}
}

func TestUpdateBadge(t *testing.T) {
	badgeRepo, _, _, service := setupBadgeTest()
	ctx := context.Background()

	// Seed an existing badge
	badge := &domain.Badge{
		BadgeId:       10,
		BadgeCode:     "TOP_WRITER",
		BadgeName:     "Top Writer",
		CriteriaType:  "ACCEPTED_ANSWERS",
		CriteriaValue: 10,
		IsActive:      true,
	}
	_ = badgeRepo.Create(ctx, badge)

	// Invalid input: badgeId <= 0
	_, err := service.UpdateBadge(ctx, 0, domain.UpdateBadgeRequest{
		BadgeName:     "Valid",
		CriteriaType:  "ACCEPTED_ANSWERS",
		CriteriaValue: 10,
	})
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput, got %v", err)
	}

	// Invalid input: empty badge name
	_, err = service.UpdateBadge(ctx, 10, domain.UpdateBadgeRequest{
		BadgeName:     "",
		CriteriaType:  "ACCEPTED_ANSWERS",
		CriteriaValue: 10,
	})
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput for empty name, got %v", err)
	}

	// Invalid input: zero criteria value
	_, err = service.UpdateBadge(ctx, 10, domain.UpdateBadgeRequest{
		BadgeName:     "Valid Name",
		CriteriaType:  "ACCEPTED_ANSWERS",
		CriteriaValue: 0,
	})
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput for zero criteria value, got %v", err)
	}

	// Invalid input: negative criteria value
	_, err = service.UpdateBadge(ctx, 10, domain.UpdateBadgeRequest{
		BadgeName:     "Valid Name",
		CriteriaType:  "ACCEPTED_ANSWERS",
		CriteriaValue: -1,
	})
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput for negative criteria, got %v", err)
	}

	// Non-existent badge
	_, err = service.UpdateBadge(ctx, 9999, domain.UpdateBadgeRequest{
		BadgeName:     "Non Existent",
		CriteriaType:  "ACCEPTED_ANSWERS",
		CriteriaValue: 10,
	})
	if err != domain.ErrBadgeNotFound {
		t.Errorf("expected ErrBadgeNotFound, got %v", err)
	}

	// Successful update
	newDesc := "Updated top writer description"
	newIcon := "https://cdn.example.com/top-writer.png"
	activeFalse := false
	staffId := int64(777)
	updated, err := service.UpdateBadge(ctx, badge.BadgeId, domain.UpdateBadgeRequest{
		BadgeName:        "Top Contributor 2026",
		Description:      &newDesc,
		IconUrl:          &newIcon,
		CriteriaType:     "ACCEPTED_ANSWERS",
		CriteriaValue:    20,
		IsActive:         &activeFalse,
		UpdatedByStaffId: &staffId,
	})
	if err != nil {
		t.Fatalf("expected success updating badge, got %v", err)
	}

	if updated.BadgeName != "Top Contributor 2026" {
		t.Errorf("expected updated name, got %s", updated.BadgeName)
	}
	if updated.CriteriaValue != 20 {
		t.Errorf("expected updated criteria value 20, got %d", updated.CriteriaValue)
	}
	if updated.IsActive != false {
		t.Errorf("expected isActive to be false, got true")
	}
	if updated.UpdatedByStaffId == nil || *updated.UpdatedByStaffId != staffId {
		t.Errorf("expected UpdatedByStaffId=%d, got %v", staffId, updated.UpdatedByStaffId)
	}
	// Verify badge code is immutable
	if updated.BadgeCode != "TOP_WRITER" {
		t.Errorf("expected badge code to remain TOP_WRITER, got %s", updated.BadgeCode)
	}
}

func TestDeleteBadge_SuccessAndReferentialConflict(t *testing.T) {
	badgeRepo, ubRepo, _, service := setupBadgeTest()
	ctx := context.Background()

	// Seed badge 20
	badge := &domain.Badge{
		BadgeId:       20,
		BadgeCode:     "COMMUNITY_HERO",
		BadgeName:     "Community Hero",
		CriteriaType:  "MANUAL_AWARD",
		CriteriaValue: 0,
		IsActive:      true,
	}
	_ = badgeRepo.Create(ctx, badge)

	// Invalid input: badgeId <= 0
	err := service.DeleteBadge(ctx, 0)
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput, got %v", err)
	}

	// Not found: badgeId 9999
	err = service.DeleteBadge(ctx, 9999)
	if err != domain.ErrBadgeNotFound {
		t.Errorf("expected ErrBadgeNotFound, got %v", err)
	}

	// Referential conflict: badge has been awarded to a user
	_ = ubRepo.Create(ctx, &domain.UserBadge{
		EngagementAccountId: 100,
		BadgeId:             badge.BadgeId,
		AwardedAt:           time.Now().UTC(),
	})

	err = service.DeleteBadge(ctx, badge.BadgeId)
	if err != domain.ErrBadgeInUse {
		t.Errorf("expected ErrBadgeInUse when badge is already awarded, got %v", err)
	}

	// Delete another badge that has NOT been awarded
	badge2 := &domain.Badge{
		BadgeId:       21,
		BadgeCode:     "UNUSED_BADGE",
		BadgeName:     "Unused Badge",
		CriteriaType:  "MANUAL_AWARD",
		CriteriaValue: 0,
		IsActive:      true,
	}
	_ = badgeRepo.Create(ctx, badge2)

	err = service.DeleteBadge(ctx, badge2.BadgeId)
	if err != nil {
		t.Fatalf("expected success deleting unused badge, got %v", err)
	}

	// Verify it cannot be retrieved anymore
	b, err := badgeRepo.GetById(ctx, badge2.BadgeId)
	if err != nil {
		t.Fatalf("unexpected error: %v", err)
	}
	if b != nil {
		t.Errorf("expected badge to be deleted from repo")
	}
}

func TestGetBadgeById(t *testing.T) {
	badgeRepo, _, _, service := setupBadgeTest()
	ctx := context.Background()

	t.Run("InvalidID_ReturnsErrInvalidInput", func(t *testing.T) {
		_, err := service.GetBadgeById(ctx, 0)
		if err != domain.ErrInvalidInput {
			t.Errorf("expected ErrInvalidInput for 0, got %v", err)
		}

		_, err = service.GetBadgeById(ctx, -10)
		if err != domain.ErrInvalidInput {
			t.Errorf("expected ErrInvalidInput for negative, got %v", err)
		}
	})

	t.Run("NonExistentID_ReturnsErrBadgeNotFound", func(t *testing.T) {
		_, err := service.GetBadgeById(ctx, 8888)
		if err != domain.ErrBadgeNotFound {
			t.Errorf("expected ErrBadgeNotFound, got %v", err)
		}
	})

	t.Run("ExistingBadge_ReturnsFullDetailFields", func(t *testing.T) {
		createdBy := int64(1001)
		updatedBy := int64(1002)
		desc := "Awarded for being top community member"
		icon := "https://example.com/top.png"
		now := time.Now().UTC()

		detailBadge := &domain.Badge{
			BadgeId:          55,
			BadgeCode:        "COMMUNITY_PILLAR",
			BadgeName:        "Community Pillar",
			Description:      &desc,
			IconUrl:          &icon,
			CriteriaType:     "KARMA_THRESHOLD",
			CriteriaValue:    500,
			IsActive:         true,
			CreatedByStaffId: &createdBy,
			UpdatedByStaffId: &updatedBy,
			CreatedAt:        now,
			UpdatedAt:        now,
		}
		_ = badgeRepo.Create(ctx, detailBadge)

		b, err := service.GetBadgeById(ctx, 55)
		if err != nil {
			t.Fatalf("expected success getting badge, got %v", err)
		}
		if b.BadgeId != 55 {
			t.Errorf("expected BadgeId=55, got %d", b.BadgeId)
		}
		if b.BadgeCode != "COMMUNITY_PILLAR" {
			t.Errorf("expected BadgeCode=COMMUNITY_PILLAR, got %s", b.BadgeCode)
		}
		if b.BadgeName != "Community Pillar" {
			t.Errorf("expected BadgeName='Community Pillar', got %s", b.BadgeName)
		}
		if b.Description == nil || *b.Description != desc {
			t.Errorf("expected Description='%s', got %v", desc, b.Description)
		}
		if b.IconUrl == nil || *b.IconUrl != icon {
			t.Errorf("expected IconUrl='%s', got %v", icon, b.IconUrl)
		}
		if b.CriteriaType != "KARMA_THRESHOLD" {
			t.Errorf("expected CriteriaType=KARMA_THRESHOLD, got %s", b.CriteriaType)
		}
		if b.CriteriaValue != 500 {
			t.Errorf("expected CriteriaValue=500, got %d", b.CriteriaValue)
		}
		if !b.IsActive {
			t.Errorf("expected IsActive=true, got false")
		}
		if b.CreatedByStaffId == nil || *b.CreatedByStaffId != createdBy {
			t.Errorf("expected CreatedByStaffId=%d, got %v", createdBy, b.CreatedByStaffId)
		}
		if b.UpdatedByStaffId == nil || *b.UpdatedByStaffId != updatedBy {
			t.Errorf("expected UpdatedByStaffId=%d, got %v", updatedBy, b.UpdatedByStaffId)
		}
	})
}

func TestListBadges_Filters(t *testing.T) {
	badgeRepo, _, _, service := setupBadgeTest()
	ctx := context.Background()

	// Seed additional badges for filtering
	inactiveBadge := &domain.Badge{
		BadgeId:       30,
		BadgeCode:     "OLD_BADGE",
		BadgeName:     "Old Inactive Badge",
		CriteriaType:  "MANUAL_AWARD",
		CriteriaValue: 0,
		IsActive:      false,
	}
	answersBadge := &domain.Badge{
		BadgeId:       31,
		BadgeCode:     "BEST_ANSWERS_MASTER",
		BadgeName:     "Best Answers Master",
		CriteriaType:  "BEST_ANSWERS_COUNT",
		CriteriaValue: 20,
		IsActive:      true,
	}
	_ = badgeRepo.Create(ctx, inactiveBadge)
	_ = badgeRepo.Create(ctx, answersBadge)

	t.Run("NoFilter_ReturnsAllWithDefaultPagination", func(t *testing.T) {
		result, err := service.ListBadges(ctx, domain.BadgeListParams{})
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if result.Total < 4 {
			t.Errorf("expected at least 4 badges, got total=%d", result.Total)
		}
		if result.Page != 1 {
			t.Errorf("expected default page=1, got %d", result.Page)
		}
		if result.PageSize != 20 {
			t.Errorf("expected default page_size=20, got %d", result.PageSize)
		}
	})

	t.Run("FilterByIsActive_True", func(t *testing.T) {
		isActive := true
		result, err := service.ListBadges(ctx, domain.BadgeListParams{IsActive: &isActive})
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		for _, b := range result.Data {
			if !b.IsActive {
				t.Errorf("expected only active badges, found inactive: %s", b.BadgeCode)
			}
		}
	})

	t.Run("FilterByIsActive_False", func(t *testing.T) {
		isActive := false
		result, err := service.ListBadges(ctx, domain.BadgeListParams{IsActive: &isActive})
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		for _, b := range result.Data {
			if b.IsActive {
				t.Errorf("expected only inactive badges, found active: %s", b.BadgeCode)
			}
		}
		if result.Total < 1 {
			t.Errorf("expected at least 1 inactive badge, got 0")
		}
	})

	t.Run("FilterByCriteriaType", func(t *testing.T) {
		result, err := service.ListBadges(ctx, domain.BadgeListParams{CriteriaType: "BEST_ANSWERS_COUNT"})
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		for _, b := range result.Data {
			if b.CriteriaType != "BEST_ANSWERS_COUNT" {
				t.Errorf("expected BEST_ANSWERS_COUNT, got %s", b.CriteriaType)
			}
		}
		if result.Total != 1 {
			t.Errorf("expected 1 badge, got %d", result.Total)
		}
	})

	t.Run("FilterByKeyword_MatchesCodeOrName", func(t *testing.T) {
		result, err := service.ListBadges(ctx, domain.BadgeListParams{Keyword: "master"})
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if result.Total < 1 {
			t.Errorf("expected at least 1 badge for keyword 'master', got 0")
		}
		for _, b := range result.Data {
			found := strings.Contains(strings.ToLower(b.BadgeCode), "master") ||
				strings.Contains(strings.ToLower(b.BadgeName), "master")
			if !found {
				t.Errorf("badge %s does not match keyword 'master'", b.BadgeCode)
			}
		}
	})

	t.Run("FilterByKeyword_NoMatch", func(t *testing.T) {
		result, err := service.ListBadges(ctx, domain.BadgeListParams{Keyword: "NON_EXISTENT_KEYWORD_XYZ"})
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if result.Total != 0 {
			t.Errorf("expected 0 badges for non-existent keyword, got %d", result.Total)
		}
	})

	t.Run("Pagination_PageSize2", func(t *testing.T) {
		result, err := service.ListBadges(ctx, domain.BadgeListParams{Page: 1, PageSize: 2})
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if len(result.Data) != 2 {
			t.Errorf("expected 2 items, got %d", len(result.Data))
		}
		if result.PageSize != 2 {
			t.Errorf("expected page_size=2, got %d", result.PageSize)
		}
	})

	t.Run("Pagination_OutOfRangePage", func(t *testing.T) {
		result, err := service.ListBadges(ctx, domain.BadgeListParams{Page: 9999, PageSize: 20})
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if len(result.Data) != 0 {
			t.Errorf("expected 0 items for out of range page, got %d", len(result.Data))
		}
	})

	t.Run("PageSizeAboveMax_ClampedTo100", func(t *testing.T) {
		result, err := service.ListBadges(ctx, domain.BadgeListParams{PageSize: 999})
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if result.PageSize != 100 {
			t.Errorf("expected page_size clamped to 100, got %d", result.PageSize)
		}
	})
}
