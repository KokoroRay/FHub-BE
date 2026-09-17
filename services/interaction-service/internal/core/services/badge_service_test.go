package services_test

import (
	"context"
	"testing"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/services"
	"github.com/stretchr/testify/assert"
)

type mockBadgeRepo struct {
	badges map[int]*domain.Badge
	inUse  map[int]bool
	nextID int
}

func newMockBadgeRepo() *mockBadgeRepo {
	return &mockBadgeRepo{
		badges: make(map[int]*domain.Badge),
		inUse:  make(map[int]bool),
		nextID: 1,
	}
}

func (m *mockBadgeRepo) Create(ctx context.Context, badge *domain.Badge) error {
	badge.BadgeID = m.nextID
	m.nextID++
	m.badges[badge.BadgeID] = badge
	return nil
}

func (m *mockBadgeRepo) GetByID(ctx context.Context, id int) (*domain.Badge, error) {
	badge, ok := m.badges[id]
	if !ok {
		return nil, domain.ErrBadgeNotFound
	}
	return badge, nil
}

func (m *mockBadgeRepo) GetAll(ctx context.Context, search string, isActive *bool) ([]domain.Badge, error) {
	var list []domain.Badge
	for _, b := range m.badges {
		if isActive != nil && b.IsActive != *isActive {
			continue
		}
		list = append(list, *b)
	}
	return list, nil
}

func (m *mockBadgeRepo) Update(ctx context.Context, badge *domain.Badge) error {
	if _, ok := m.badges[badge.BadgeID]; !ok {
		return domain.ErrBadgeNotFound
	}
	m.badges[badge.BadgeID] = badge
	return nil
}

func (m *mockBadgeRepo) Delete(ctx context.Context, id int) error {
	delete(m.badges, id)
	return nil
}

func (m *mockBadgeRepo) GetByCode(ctx context.Context, code string) (*domain.Badge, error) {
	for _, b := range m.badges {
		if b.BadgeCode == code {
			return b, nil
		}
	}
	return nil, nil
}

func (m *mockBadgeRepo) GetByName(ctx context.Context, name string) (*domain.Badge, error) {
	for _, b := range m.badges {
		if b.BadgeName == name {
			return b, nil
		}
	}
	return nil, nil
}

func (m *mockBadgeRepo) IsInUse(ctx context.Context, badgeID int) (bool, error) {
	return m.inUse[badgeID], nil
}

func TestBadgeService_CreateBadge(t *testing.T) {
	repo := newMockBadgeRepo()
	svc := services.NewBadgeService(repo)
	ctx := context.Background()

	t.Run("Success", func(t *testing.T) {
		req := &domain.CreateBadgeRequest{
			BadgeCode:      "gold_star",
			BadgeName:      "Gold Star",
			Description:    "Awarded for excellence",
			PointThreshold: 100,
		}

		badge, err := svc.CreateBadge(ctx, req)
		assert.NoError(t, err)
		assert.NotNil(t, badge)
		assert.Equal(t, "GOLD_STAR", badge.BadgeCode)
		assert.Equal(t, "Gold Star", badge.BadgeName)
		assert.True(t, badge.IsActive)
	})

	t.Run("InvalidInput_EmptyCode", func(t *testing.T) {
		req := &domain.CreateBadgeRequest{
			BadgeCode:      "",
			BadgeName:      "Gold Star",
			PointThreshold: 10,
		}
		_, err := svc.CreateBadge(ctx, req)
		assert.ErrorIs(t, err, domain.ErrInvalidInput)
	})

	t.Run("DuplicateCode", func(t *testing.T) {
		req1 := &domain.CreateBadgeRequest{BadgeCode: "dup_code", BadgeName: "Name 1", PointThreshold: 10}
		_, err := svc.CreateBadge(ctx, req1)
		assert.NoError(t, err)

		req2 := &domain.CreateBadgeRequest{BadgeCode: "dup_code", BadgeName: "Name 2", PointThreshold: 10}
		_, err = svc.CreateBadge(ctx, req2)
		assert.ErrorIs(t, err, domain.ErrBadgeCodeExists)
	})
}

func TestBadgeService_UpdateAndDelete(t *testing.T) {
	repo := newMockBadgeRepo()
	svc := services.NewBadgeService(repo)
	ctx := context.Background()

	badge, _ := svc.CreateBadge(ctx, &domain.CreateBadgeRequest{
		BadgeCode:      "initial",
		BadgeName:      "Initial Badge",
		PointThreshold: 50,
	})

	t.Run("UpdateSuccess", func(t *testing.T) {
		updated, err := svc.UpdateBadge(ctx, badge.BadgeID, &domain.UpdateBadgeRequest{
			BadgeCode:      "updated_code",
			BadgeName:      "Updated Name",
			PointThreshold: 100,
		})
		assert.NoError(t, err)
		assert.Equal(t, "UPDATED_CODE", updated.BadgeCode)
		assert.Equal(t, "Updated Name", updated.BadgeName)
	})

	t.Run("DeleteInUse_ShouldFail", func(t *testing.T) {
		repo.inUse[badge.BadgeID] = true
		err := svc.DeleteBadge(ctx, badge.BadgeID)
		assert.ErrorIs(t, err, domain.ErrBadgeInUse)
	})

	t.Run("DeleteSuccess", func(t *testing.T) {
		repo.inUse[badge.BadgeID] = false
		err := svc.DeleteBadge(ctx, badge.BadgeID)
		assert.NoError(t, err)

		_, err = svc.GetBadgeByID(ctx, badge.BadgeID)
		assert.ErrorIs(t, err, domain.ErrBadgeNotFound)
	})
}
