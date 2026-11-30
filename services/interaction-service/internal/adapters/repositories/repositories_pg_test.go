package repositories_test

import (
	"bufio"
	"context"
	"fmt"
	"os"
	"path/filepath"
	"strings"
	"testing"
	"time"

	"github.com/fhub/interaction-service/internal/adapters/repositories"
	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/stretchr/testify/assert"
	"github.com/stretchr/testify/require"
	"gorm.io/driver/postgres"
	"gorm.io/gorm"
	"gorm.io/gorm/logger"
	"gorm.io/gorm/schema"
)

func loadEnvMap(envPath string) map[string]string {
	m := map[string]string{}
	f, err := os.Open(envPath)
	if err != nil {
		return m
	}
	defer f.Close()
	sc := bufio.NewScanner(f)
	for sc.Scan() {
		line := strings.TrimSpace(sc.Text())
		if line == "" || strings.HasPrefix(line, "#") {
			continue
		}
		parts := strings.SplitN(line, "=", 2)
		if len(parts) == 2 {
			k := strings.TrimSpace(parts[0])
			v := strings.Trim(strings.TrimSpace(parts[1]), `"'`)
			m[k] = v
		}
	}
	return m
}

func openTempInteractionPostgres(t *testing.T) *gorm.DB {
	t.Helper()
	beRoot := filepath.Join("..", "..", "..", "..", "..")
	env := loadEnvMap(filepath.Join(beRoot, ".env"))
	pwd := os.Getenv("POSTGRES_PASSWORD")
	if pwd == "" {
		pwd = env["POSTGRES_PASSWORD"]
	}
	if pwd == "" {
		t.Skip("POSTGRES_PASSWORD not configured; skipping PostgreSQL repository tests")
	}
	user := env["POSTGRES_USER"]
	if user == "" {
		user = "postgres"
	}
	port := env["DB_PORT"]
	if port == "" {
		port = "5432"
	}

	adminDSN := fmt.Sprintf("host=localhost port=%s user=%s password=%s dbname=postgres sslmode=disable", port, user, pwd)
	adminDB, err := gorm.Open(postgres.Open(adminDSN), &gorm.Config{Logger: logger.Discard})
	if err != nil {
		t.Skipf("Local PostgreSQL unreachable: %v", err)
	}
	sqlAdmin, err := adminDB.DB()
	require.NoError(t, err)

	dbName := fmt.Sprintf("fhub_int_test_%d", time.Now().UnixNano())
	require.NoError(t, adminDB.Exec(fmt.Sprintf(`CREATE DATABASE "%s"`, dbName)).Error)
	t.Cleanup(func() {
		_ = adminDB.Exec(fmt.Sprintf(`DROP DATABASE IF EXISTS "%s" WITH (FORCE)`, dbName)).Error
		_ = sqlAdmin.Close()
	})

	testDSN := fmt.Sprintf("host=localhost port=%s user=%s password=%s dbname=%s sslmode=disable", port, user, pwd, dbName)
	db, err := gorm.Open(postgres.Open(testDSN), &gorm.Config{
		Logger: logger.Discard,
		NamingStrategy: schema.NamingStrategy{
			TablePrefix: "Interaction.",
			NoLowerCase: true,
		},
	})
	require.NoError(t, err)
	sqlTest, err := db.DB()
	require.NoError(t, err)
	t.Cleanup(func() { _ = sqlTest.Close() })

	initSQL, err := os.ReadFile(filepath.Join(beRoot, "deploy", "init-db.sql"))
	require.NoError(t, err)
	require.NoError(t, db.Exec(string(initSQL)).Error)
	return db
}

func TestInteractionRepositories_PostgresEndToEnd(t *testing.T) {
	db := openTempInteractionPostgres(t)
	ctx := context.Background()

	// 1. EngagementAccountRepository
	accRepo := repositories.NewEngagementAccountRepository(db)
	missingAcc, err := accRepo.GetByUserId(ctx, 99999)
	require.NoError(t, err)
	assert.Nil(t, missingAcc)

	acc1 := &domain.EngagementAccount{UserId: 101, ReputationScore: 10, IsActive: true, CreatedAt: time.Now(), UpdatedAt: time.Now()}
	require.NoError(t, accRepo.Create(ctx, acc1))
	assert.Greater(t, acc1.EngagementAccountId, int64(0))

	acc2 := &domain.EngagementAccount{UserId: 102, ReputationScore: 5, IsActive: true, CreatedAt: time.Now(), UpdatedAt: time.Now()}
	require.NoError(t, accRepo.Create(ctx, acc2))

	gotAcc, err := accRepo.GetByUserId(ctx, 101)
	require.NoError(t, err)
	require.NotNil(t, gotAcc)
	gotById, err := accRepo.GetById(ctx, acc1.EngagementAccountId)
	require.NoError(t, err)
	require.NotNil(t, gotById)

	acc1.ReputationScore = 25
	require.NoError(t, accRepo.Update(ctx, acc1))
	updatedAcc, err := accRepo.UpdateScore(ctx, acc1.EngagementAccountId, 15)
	require.NoError(t, err)
	assert.Equal(t, 40, updatedAcc.ReputationScore)

	// 2. EngagementTargetRepository
	tgtRepo := repositories.NewEngagementTargetRepository(db)
	missingTgt, err := tgtRepo.GetByExternalIdAndType(ctx, 888, "Question")
	require.NoError(t, err)
	assert.Nil(t, missingTgt)

	ownerId := int64(102)
	tgt := &domain.EngagementTarget{TargetType: "Question", ExternalTargetId: 500, OwnerUserId: &ownerId, IsActive: true, CreatedAt: time.Now(), UpdatedAt: time.Now()}
	require.NoError(t, tgtRepo.Create(ctx, tgt))
	gotTgt, err := tgtRepo.GetByExternalIdAndType(ctx, 500, "Question")
	require.NoError(t, err)
	require.NotNil(t, gotTgt)

	userTgt := &domain.EngagementTarget{TargetType: "USER", ExternalTargetId: 102, OwnerUserId: &ownerId, IsActive: true, CreatedAt: time.Now(), UpdatedAt: time.Now()}
	require.NoError(t, tgtRepo.Create(ctx, userTgt))

	// 3. BookmarkRepository
	bmRepo := repositories.NewBookmarkRepository(db)
	note := "exam prep"
	bm := &domain.Bookmark{EngagementTargetId: tgt.EngagementTargetId, EngagementAccountId: acc1.EngagementAccountId, Note: &note, CreatedAt: time.Now()}
	require.NoError(t, bmRepo.Create(ctx, bm))
	exists, err := bmRepo.CheckExists(ctx, acc1.EngagementAccountId, tgt.EngagementTargetId)
	require.NoError(t, err)
	assert.True(t, exists)

	gotBm, err := bmRepo.GetById(ctx, bm.BookmarkId)
	require.NoError(t, err)
	require.NotNil(t, gotBm)
	byAcc, err := bmRepo.GetByAccountId(ctx, acc1.EngagementAccountId)
	require.NoError(t, err)
	assert.Len(t, byAcc, 1)
	byType, err := bmRepo.GetByAccountIdAndType(ctx, acc1.EngagementAccountId, "Question")
	require.NoError(t, err)
	assert.Len(t, byType, 1)
	byAccTgt, err := bmRepo.GetByAccountAndTarget(ctx, acc1.EngagementAccountId, tgt.EngagementTargetId)
	require.NoError(t, err)
	require.NotNil(t, byAccTgt)

	require.NoError(t, bmRepo.Delete(ctx, bm.BookmarkId, acc1.EngagementAccountId))
	newNote := "restored note"
	restored, err := bmRepo.Restore(ctx, bm.BookmarkId, &newNote)
	require.NoError(t, err)
	assert.Nil(t, restored.RemovedAt)

	// 4. VoteRepository
	voteRepo := repositories.NewVoteRepository(db)
	v := &domain.Vote{EngagementTargetId: tgt.EngagementTargetId, EngagementAccountId: acc1.EngagementAccountId, VoteValue: 1, CreatedAt: time.Now(), UpdatedAt: time.Now()}
	require.NoError(t, voteRepo.Create(ctx, v))
	gotVote, err := voteRepo.GetByAccountAndTarget(ctx, acc1.EngagementAccountId, tgt.EngagementTargetId)
	require.NoError(t, err)
	require.NotNil(t, gotVote)
	votes, err := voteRepo.GetVotesByAccountId(ctx, acc1.EngagementAccountId)
	require.NoError(t, err)
	assert.Len(t, votes, 1)
	cnt, err := voteRepo.CountByTargetAndValue(ctx, tgt.EngagementTargetId, 1)
	require.NoError(t, err)
	assert.Equal(t, int64(1), cnt)
	v.VoteValue = -1
	require.NoError(t, voteRepo.UpdateVote(ctx, v))

	// 5. ReputationRuleRepository
	ruleRepo := repositories.NewReputationRuleRepository(db)
	maxDaily := 100
	rule := &domain.ReputationRule{RuleCode: "TEST_UPVOTE", RuleName: "Test Upvote", EventType: "VOTE_UP", PointsDelta: 10, DailyLimit: &maxDaily, IsActive: true, CreatedAt: time.Now(), UpdatedAt: time.Now()}
	require.NoError(t, ruleRepo.Create(ctx, rule))
	gotRule, err := ruleRepo.GetById(ctx, rule.ReputationRuleId)
	require.NoError(t, err)
	require.NotNil(t, gotRule)
	gotByCode, err := ruleRepo.GetByCode(ctx, "TEST_UPVOTE")
	require.NoError(t, err)
	require.NotNil(t, gotByCode)
	activeRules, err := ruleRepo.ListActive(ctx)
	require.NoError(t, err)
	assert.NotEmpty(t, activeRules)
	isActive := true
	rulesList, totalRules, err := ruleRepo.List(ctx, domain.ReputationRulesListParams{IsActive: &isActive, EventType: "VOTE_UP", Keyword: "Upvote", Page: 1, PageSize: 10, SortBy: "points_delta", SortDir: "desc"})
	require.NoError(t, err)
	assert.GreaterOrEqual(t, totalRules, int64(1))
	assert.NotEmpty(t, rulesList)
	rule.PointsDelta = 15
	require.NoError(t, ruleRepo.Update(ctx, rule))

	// 6. ReputationTransactionRepository
	txRepo := repositories.NewReputationTransactionRepository(db)
	srcType := "Question"
	srcId := int64(500)
	rtx := &domain.ReputationTransaction{EngagementAccountId: acc1.EngagementAccountId, ReputationRuleId: rule.ReputationRuleId, VoteId: &v.VoteId, PointsDelta: 10, SourceType: &srcType, SourceId: &srcId, CreatedAt: time.Now()}
	require.NoError(t, txRepo.Create(ctx, rtx))
	pts, err := txRepo.GetTodayPointsByRule(ctx, acc1.EngagementAccountId, rule.ReputationRuleId, time.Now().Truncate(24*time.Hour))
	require.NoError(t, err)
	assert.GreaterOrEqual(t, pts, 10)
	dupVote, err := txRepo.CheckDuplicateVote(ctx, v.VoteId)
	require.NoError(t, err)
	assert.True(t, dupVote)
	dupSrc, err := txRepo.CheckDuplicateSource(ctx, acc1.EngagementAccountId, rule.ReputationRuleId, "Question", 500)
	require.NoError(t, err)
	assert.True(t, dupSrc)
	txItems, txTotal, err := txRepo.ListByAccountId(ctx, acc1.EngagementAccountId, 10, 0)
	require.NoError(t, err)
	assert.Equal(t, int64(1), txTotal)
	assert.Len(t, txItems, 1)

	// 7. BadgeRepository & 8. UserBadgeRepository
	badgeRepo := repositories.NewBadgeRepository(db)
	badge := &domain.Badge{BadgeCode: "TEST_STAR", BadgeName: "Test Star", CriteriaType: "KARMA_THRESHOLD", CriteriaValue: 10, IsActive: true, CreatedAt: time.Now(), UpdatedAt: time.Now()}
	require.NoError(t, badgeRepo.Create(ctx, badge))
	gotBadge, err := badgeRepo.GetById(ctx, badge.BadgeId)
	require.NoError(t, err)
	require.NotNil(t, gotBadge)
	gotBadgeCode, err := badgeRepo.GetByCode(ctx, "TEST_STAR")
	require.NoError(t, err)
	require.NotNil(t, gotBadgeCode)
	activeBadges, err := badgeRepo.ListActive(ctx)
	require.NoError(t, err)
	assert.NotEmpty(t, activeBadges)
	badgesList, badgesTotal, err := badgeRepo.List(ctx, domain.BadgeListParams{CriteriaType: "KARMA_THRESHOLD", IsActive: &isActive, Keyword: "Star", Page: 1, PageSize: 10, SortBy: "criteria_value", SortDir: "desc"})
	require.NoError(t, err)
	assert.GreaterOrEqual(t, badgesTotal, int64(1))
	assert.NotEmpty(t, badgesList)
	badge.BadgeName = "Updated Star"
	require.NoError(t, badgeRepo.Update(ctx, badge))

	ubRepo := repositories.NewUserBadgeRepository(db)
	ub := &domain.UserBadge{EngagementAccountId: acc1.EngagementAccountId, BadgeId: badge.BadgeId, AwardedAt: time.Now()}
	require.NoError(t, ubRepo.Create(ctx, ub))
	gotUb, err := ubRepo.GetById(ctx, ub.UserBadgeId)
	require.NoError(t, err)
	require.NotNil(t, gotUb)
	gotUbPair, err := ubRepo.GetByAccountAndBadge(ctx, acc1.EngagementAccountId, badge.BadgeId)
	require.NoError(t, err)
	require.NotNil(t, gotUbPair)
	activeUbs, err := ubRepo.ListActiveByAccountId(ctx, acc1.EngagementAccountId)
	require.NoError(t, err)
	assert.Len(t, activeUbs, 1)
	ubCnt, err := ubRepo.CountByBadgeId(ctx, badge.BadgeId)
	require.NoError(t, err)
	assert.Equal(t, int64(1), ubCnt)
	require.NoError(t, ubRepo.Revoke(ctx, ub.UserBadgeId, time.Now()))

	// Delete a fresh unused badge to cover BadgeRepository.Delete
	badge2 := &domain.Badge{BadgeCode: "DEL_BADGE", BadgeName: "Delete Me", CriteriaType: "KARMA_THRESHOLD", CriteriaValue: 5, IsActive: true, CreatedAt: time.Now(), UpdatedAt: time.Now()}
	require.NoError(t, badgeRepo.Create(ctx, badge2))
	require.NoError(t, badgeRepo.Delete(ctx, badge2.BadgeId))

	// 9. FollowRepository
	followRepo := repositories.NewFollowRepository(db)
	require.NoError(t, followRepo.Follow(ctx, acc1.EngagementAccountId, userTgt.EngagementTargetId))
	isF, err := followRepo.IsFollowing(ctx, acc1.EngagementAccountId, userTgt.EngagementTargetId)
	require.NoError(t, err)
	assert.True(t, isF)
	fCnt, err := followRepo.GetFollowersCount(ctx, userTgt.EngagementTargetId)
	require.NoError(t, err)
	assert.Equal(t, int64(1), fCnt)
	ingCnt, err := followRepo.GetFollowingCount(ctx, acc1.EngagementAccountId)
	require.NoError(t, err)
	assert.Equal(t, int64(1), ingCnt)
	fItems, fTotal, err := followRepo.GetFollowers(ctx, userTgt.EngagementTargetId, 1, 10)
	require.NoError(t, err)
	assert.Equal(t, int64(1), fTotal)
	assert.Len(t, fItems, 1)
	ingItems, ingTotal, err := followRepo.GetFollowing(ctx, acc1.EngagementAccountId, 1, 10)
	require.NoError(t, err)
	assert.Equal(t, int64(1), ingTotal)
	assert.Len(t, ingItems, 1)
	require.NoError(t, followRepo.Unfollow(ctx, acc1.EngagementAccountId, userTgt.EngagementTargetId))
}
