package services_test

import (
	"context"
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

func (m *MockBadgeRepo) List(ctx context.Context) ([]domain.Badge, error) {
	return m.allBadges, nil
}

func (m *MockBadgeRepo) ListActive(ctx context.Context) ([]domain.Badge, error) {
	var active []domain.Badge
	for _, b := range m.allBadges {
		if b.IsActive {
			active = append(active, b)
		}
	}
	return active, nil
}

func (m *MockBadgeRepo) Create(ctx context.Context, badge *domain.Badge) error {
	if m.createErr != nil {
		return m.createErr
	}
	badge.BadgeId = int64(len(m.allBadges) + 1)
	m.allBadges = append(m.allBadges, *badge)
	m.badgesByCode[badge.BadgeCode] = badge
	m.badgesById[badge.BadgeId] = badge
	return nil
}

func (m *MockBadgeRepo) Update(ctx context.Context, badge *domain.Badge) error {
	return nil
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

	// Invalid input
	_, err := service.CreateBadge(ctx, domain.CreateBadgeRequest{})
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput, got %v", err)
	}

	// Duplicate code
	_, err = service.CreateBadge(ctx, domain.CreateBadgeRequest{
		BadgeCode:    "KARMA_BRONZE",
		BadgeName:    "Duplicate",
		CriteriaType: "KARMA_THRESHOLD",
	})
	if err != domain.ErrInvalidInput {
		t.Errorf("expected ErrInvalidInput for duplicate badge, got %v", err)
	}

	desc := "Awarded to verified FPT mentors"
	newBadge, err := service.CreateBadge(ctx, domain.CreateBadgeRequest{
		BadgeCode:     "MENTOR_BADGE",
		BadgeName:     "FPT Mentor",
		Description:   &desc,
		CriteriaType:  "MANUAL_AWARD",
		CriteriaValue: 0,
	})
	if err != nil {
		t.Fatalf("expected success creating badge, got: %v", err)
	}
	if newBadge.BadgeCode != "MENTOR_BADGE" {
		t.Errorf("expected MENTOR_BADGE, got %s", newBadge.BadgeCode)
	}

	badges, err := service.ListBadges(ctx)
	if err != nil {
		t.Fatalf("expected success listing badges, got: %v", err)
	}
	if len(badges) != 3 { // 2 seeded active + 1 newly created
		t.Errorf("expected 3 active badges, got %d", len(badges))
	}
}
