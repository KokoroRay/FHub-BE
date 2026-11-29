package services_test

import (
	"context"
	"errors"
	"testing"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/services"
	"github.com/stretchr/testify/assert"
	"github.com/stretchr/testify/require"
)

type mockFollowRepo struct {
	followErr         error
	unfollowErr       error
	isFollowingRes    bool
	isFollowingErr    error
	followersCnt      int64
	followersCntErr   error
	followingCnt      int64
	followingCntErr   error
	followersItems    []domain.FollowUserItem
	followersTotal    int64
	followersErr      error
	followingItems    []domain.FollowUserItem
	followingTotal    int64
	followingErr      error
}

func (m *mockFollowRepo) Follow(ctx context.Context, accountId int64, targetId int64) error {
	return m.followErr
}
func (m *mockFollowRepo) Unfollow(ctx context.Context, accountId int64, targetId int64) error {
	return m.unfollowErr
}
func (m *mockFollowRepo) IsFollowing(ctx context.Context, accountId int64, targetId int64) (bool, error) {
	return m.isFollowingRes, m.isFollowingErr
}
func (m *mockFollowRepo) GetFollowersCount(ctx context.Context, targetId int64) (int64, error) {
	return m.followersCnt, m.followersCntErr
}
func (m *mockFollowRepo) GetFollowingCount(ctx context.Context, accountId int64) (int64, error) {
	return m.followingCnt, m.followingCntErr
}
func (m *mockFollowRepo) GetFollowers(ctx context.Context, targetId int64, page int, pageSize int) ([]domain.FollowUserItem, int64, error) {
	return m.followersItems, m.followersTotal, m.followersErr
}
func (m *mockFollowRepo) GetFollowing(ctx context.Context, accountId int64, page int, pageSize int) ([]domain.FollowUserItem, int64, error) {
	return m.followingItems, m.followingTotal, m.followingErr
}

type mockFollowAccountRepo struct {
	accounts  map[int64]*domain.EngagementAccount
	getErr    error
	createErr error
}

func (m *mockFollowAccountRepo) GetByUserId(ctx context.Context, userId int64) (*domain.EngagementAccount, error) {
	if m.getErr != nil {
		return nil, m.getErr
	}
	if m.accounts == nil {
		return nil, nil
	}
	return m.accounts[userId], nil
}
func (m *mockFollowAccountRepo) GetById(ctx context.Context, accountId int64) (*domain.EngagementAccount, error) {
	return nil, nil
}
func (m *mockFollowAccountRepo) Create(ctx context.Context, account *domain.EngagementAccount) error {
	if m.createErr != nil {
		return m.createErr
	}
	account.EngagementAccountId = account.UserId * 10
	if m.accounts == nil {
		m.accounts = map[int64]*domain.EngagementAccount{}
	}
	m.accounts[account.UserId] = account
	return nil
}
func (m *mockFollowAccountRepo) Update(ctx context.Context, account *domain.EngagementAccount) error {
	return nil
}
func (m *mockFollowAccountRepo) UpdateScore(ctx context.Context, accountId int64, delta int) (*domain.EngagementAccount, error) {
	return nil, nil
}

type mockFollowTargetRepo struct {
	targets   map[int64]*domain.EngagementTarget
	getErr    error
	createErr error
}

func (m *mockFollowTargetRepo) GetByExternalIdAndType(ctx context.Context, externalTargetId int64, targetType string) (*domain.EngagementTarget, error) {
	if m.getErr != nil {
		return nil, m.getErr
	}
	if m.targets == nil {
		return nil, nil
	}
	return m.targets[externalTargetId], nil
}
func (m *mockFollowTargetRepo) Create(ctx context.Context, target *domain.EngagementTarget) error {
	if m.createErr != nil {
		return m.createErr
	}
	target.EngagementTargetId = target.ExternalTargetId * 100
	if m.targets == nil {
		m.targets = map[int64]*domain.EngagementTarget{}
	}
	m.targets[target.ExternalTargetId] = target
	return nil
}

func TestFollowService_FollowUser(t *testing.T) {
	ctx := context.Background()

	t.Run("cannot follow self", func(t *testing.T) {
		svc := services.NewFollowService(&mockFollowRepo{}, &mockFollowTargetRepo{}, &mockFollowAccountRepo{})
		err := svc.FollowUser(ctx, 5, 5)
		assert.ErrorIs(t, err, services.ErrCannotFollowSelf)
	})

	t.Run("creates missing account and target and follows", func(t *testing.T) {
		svc := services.NewFollowService(&mockFollowRepo{}, &mockFollowTargetRepo{}, &mockFollowAccountRepo{})
		err := svc.FollowUser(ctx, 1, 2)
		assert.NoError(t, err)
	})

	t.Run("account get error", func(t *testing.T) {
		svc := services.NewFollowService(&mockFollowRepo{}, &mockFollowTargetRepo{}, &mockFollowAccountRepo{getErr: errors.New("db")})
		assert.ErrorIs(t, svc.FollowUser(ctx, 1, 2), domain.ErrInternal)
	})

	t.Run("account create error", func(t *testing.T) {
		svc := services.NewFollowService(&mockFollowRepo{}, &mockFollowTargetRepo{}, &mockFollowAccountRepo{createErr: errors.New("db")})
		assert.ErrorIs(t, svc.FollowUser(ctx, 1, 2), domain.ErrInternal)
	})

	t.Run("target get error", func(t *testing.T) {
		svc := services.NewFollowService(&mockFollowRepo{}, &mockFollowTargetRepo{getErr: errors.New("db")}, &mockFollowAccountRepo{})
		assert.ErrorIs(t, svc.FollowUser(ctx, 1, 2), domain.ErrInternal)
	})

	t.Run("target create error", func(t *testing.T) {
		svc := services.NewFollowService(&mockFollowRepo{}, &mockFollowTargetRepo{createErr: errors.New("db")}, &mockFollowAccountRepo{})
		assert.ErrorIs(t, svc.FollowUser(ctx, 1, 2), domain.ErrInternal)
	})
}

func TestFollowService_UnfollowAndStatus(t *testing.T) {
	ctx := context.Background()

	accRepo := &mockFollowAccountRepo{accounts: map[int64]*domain.EngagementAccount{1: {EngagementAccountId: 10, UserId: 1}}}
	tgtRepo := &mockFollowTargetRepo{targets: map[int64]*domain.EngagementTarget{2: {EngagementTargetId: 20, ExternalTargetId: 2}}}
	fRepo := &mockFollowRepo{isFollowingRes: true}
	svc := services.NewFollowService(fRepo, tgtRepo, accRepo)

	// Unfollow missing account or missing target returns nil
	assert.NoError(t, svc.UnfollowUser(ctx, 99, 2))
	assert.NoError(t, svc.UnfollowUser(ctx, 1, 99))
	assert.NoError(t, svc.UnfollowUser(ctx, 1, 2))

	// GetFollowStatus branches
	res, err := svc.GetFollowStatus(ctx, 0, 2)
	require.NoError(t, err)
	assert.False(t, res.IsFollowing)

	res, err = svc.GetFollowStatus(ctx, 99, 2)
	require.NoError(t, err)
	assert.False(t, res.IsFollowing)

	res, err = svc.GetFollowStatus(ctx, 1, 99)
	require.NoError(t, err)
	assert.False(t, res.IsFollowing)

	res, err = svc.GetFollowStatus(ctx, 1, 2)
	require.NoError(t, err)
	assert.True(t, res.IsFollowing)

	fRepo.isFollowingErr = errors.New("db")
	_, err = svc.GetFollowStatus(ctx, 1, 2)
	assert.Error(t, err)
}

func TestFollowService_StatsAndLists(t *testing.T) {
	ctx := context.Background()
	accRepo := &mockFollowAccountRepo{accounts: map[int64]*domain.EngagementAccount{
		1: {EngagementAccountId: 10, UserId: 1},
		2: {EngagementAccountId: 20, UserId: 2},
	}}
	tgtRepo := &mockFollowTargetRepo{targets: map[int64]*domain.EngagementTarget{
		2: {EngagementTargetId: 200, ExternalTargetId: 2},
	}}
	fRepo := &mockFollowRepo{
		followersCnt:   5,
		followingCnt:   3,
		isFollowingRes: true,
		followersItems: []domain.FollowUserItem{{UserId: 1}},
		followersTotal: 1,
		followingItems: []domain.FollowUserItem{{UserId: 3}},
		followingTotal: 1,
	}
	svc := services.NewFollowService(fRepo, tgtRepo, accRepo)

	stats, err := svc.GetFollowStats(ctx, 1, 2)
	require.NoError(t, err)
	assert.Equal(t, int64(5), stats.FollowersCount)
	assert.Equal(t, int64(3), stats.FollowingCount)
	assert.True(t, stats.IsFollowing)

	followers, err := svc.GetFollowers(ctx, 2, 1, 20)
	require.NoError(t, err)
	assert.Equal(t, int64(1), followers.TotalCount)

	following, err := svc.GetFollowing(ctx, 2, 1, 20)
	require.NoError(t, err)
	assert.Equal(t, int64(1), following.TotalCount)

	// Error branches
	fRepo.followersCntErr = errors.New("cnt err")
	_, err = svc.GetFollowStats(ctx, 1, 2)
	assert.Error(t, err)
	fRepo.followersCntErr = nil

	fRepo.followingCntErr = errors.New("cnt err")
	_, err = svc.GetFollowStats(ctx, 1, 2)
	assert.Error(t, err)
	fRepo.followingCntErr = nil

	fRepo.followersErr = errors.New("list err")
	_, err = svc.GetFollowers(ctx, 2, 1, 20)
	assert.Error(t, err)

	fRepo.followingErr = errors.New("list err")
	_, err = svc.GetFollowing(ctx, 2, 1, 20)
	assert.Error(t, err)

	svcErrTgt := services.NewFollowService(fRepo, &mockFollowTargetRepo{getErr: errors.New("db")}, accRepo)
	_, err = svcErrTgt.GetFollowStats(ctx, 1, 2)
	assert.Error(t, err)
	_, err = svcErrTgt.GetFollowers(ctx, 2, 1, 20)
	assert.Error(t, err)

	svcErrAcc := services.NewFollowService(fRepo, tgtRepo, &mockFollowAccountRepo{getErr: errors.New("db")})
	_, err = svcErrAcc.GetFollowStats(ctx, 1, 2)
	assert.Error(t, err)
	_, err = svcErrAcc.GetFollowing(ctx, 2, 1, 20)
	assert.Error(t, err)
}
