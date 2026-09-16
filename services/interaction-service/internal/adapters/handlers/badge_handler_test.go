package handlers_test

import (
	"bytes"
	"context"
	"encoding/json"
	"net/http"
	"net/http/httptest"
	"testing"

	"github.com/fhub/interaction-service/internal/adapters/handlers"
	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/services"
	"github.com/stretchr/testify/assert"
)

type dummyBadgeRepo struct {
	badges map[int]*domain.Badge
	nextID int
}

func newDummyBadgeRepo() *dummyBadgeRepo {
	return &dummyBadgeRepo{
		badges: make(map[int]*domain.Badge),
		nextID: 1,
	}
}

func (m *dummyBadgeRepo) Create(ctx context.Context, b *domain.Badge) error {
	b.BadgeID = m.nextID
	m.nextID++
	m.badges[b.BadgeID] = b
	return nil
}

func (m *dummyBadgeRepo) GetByID(ctx context.Context, id int) (*domain.Badge, error) {
	b, ok := m.badges[id]
	if !ok {
		return nil, domain.ErrBadgeNotFound
	}
	return b, nil
}

func (m *dummyBadgeRepo) GetAll(ctx context.Context, search string, isActive *bool) ([]domain.Badge, error) {
	var list []domain.Badge
	for _, b := range m.badges {
		list = append(list, *b)
	}
	return list, nil
}

func (m *dummyBadgeRepo) Update(ctx context.Context, b *domain.Badge) error {
	m.badges[b.BadgeID] = b
	return nil
}

func (m *dummyBadgeRepo) Delete(ctx context.Context, id int) error {
	delete(m.badges, id)
	return nil
}

func (m *dummyBadgeRepo) GetByCode(ctx context.Context, code string) (*domain.Badge, error) {
	for _, b := range m.badges {
		if b.BadgeCode == code {
			return b, nil
		}
	}
	return nil, nil
}

func (m *dummyBadgeRepo) GetByName(ctx context.Context, name string) (*domain.Badge, error) {
	for _, b := range m.badges {
		if b.BadgeName == name {
			return b, nil
		}
	}
	return nil, nil
}

func (m *dummyBadgeRepo) IsInUse(ctx context.Context, badgeID int) (bool, error) {
	return false, nil
}

func TestBadgeHandler_HTTPRoutes(t *testing.T) {
	repo := newDummyBadgeRepo()
	svc := services.NewBadgeService(repo)
	handler := handlers.NewBadgeHandler(svc)
	router := handlers.SetupRouter(handler)

	t.Run("CreateBadge_Success", func(t *testing.T) {
		payload := map[string]interface{}{
			"badge_code":      "top_contributor",
			"badge_name":      "Top Contributor",
			"description":     "Awarded for top posts",
			"point_threshold": 500,
		}
		body, _ := json.Marshal(payload)
		req := httptest.NewRequest(http.MethodPost, "/api/admin/badges", bytes.NewBuffer(body))
		rec := httptest.NewRecorder()

		router.ServeHTTP(rec, req)
		assert.Equal(t, http.StatusCreated, rec.Code)
	})

	t.Run("GetBadgesList_Success", func(t *testing.T) {
		req := httptest.NewRequest(http.MethodGet, "/api/admin/badges", nil)
		rec := httptest.NewRecorder()

		router.ServeHTTP(rec, req)
		assert.Equal(t, http.StatusOK, rec.Code)
	})

	t.Run("GetBadgeByID_NotFound", func(t *testing.T) {
		req := httptest.NewRequest(http.MethodGet, "/api/admin/badges/999", nil)
		rec := httptest.NewRecorder()

		router.ServeHTTP(rec, req)
		assert.Equal(t, http.StatusNotFound, rec.Code)
	})
}
