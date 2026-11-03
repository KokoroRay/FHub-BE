package ports

import (
	"context"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
)

// IBookmarkRepository defines database operations for Bookmarks
type IBookmarkRepository interface {
	Create(ctx context.Context, bookmark *domain.Bookmark) error
	Delete(ctx context.Context, bookmarkId int64, accountId int64) error
	GetById(ctx context.Context, bookmarkId int64) (*domain.Bookmark, error)
	GetByAccountId(ctx context.Context, accountId int64) ([]domain.Bookmark, error)
	GetByAccountIdAndType(ctx context.Context, accountId int64, targetType string) ([]domain.Bookmark, error)
	CheckExists(ctx context.Context, accountId int64, targetId int64) (bool, error)
	GetByAccountAndTarget(ctx context.Context, accountId int64, targetId int64) (*domain.Bookmark, error)
	Restore(ctx context.Context, bookmarkId int64, note *string) (*domain.Bookmark, error)
}

// IVoteRepository defines database operations for Votes
type IVoteRepository interface {
	GetVotesByAccountId(ctx context.Context, accountId int64) ([]domain.Vote, error)
	// GetByAccountAndTarget finds an existing vote (active or revoked) for the account+target pair.
	GetByAccountAndTarget(ctx context.Context, accountId int64, targetId int64) (*domain.Vote, error)
	// Create inserts a new Vote row.
	Create(ctx context.Context, vote *domain.Vote) error
	// UpdateVote persists mutations on an existing Vote (VoteValue, UpdatedAt, RevokedAt).
	UpdateVote(ctx context.Context, vote *domain.Vote) error
	// CountByTargetAndValue counts active (non-revoked) votes with a given value for a target.
	CountByTargetAndValue(ctx context.Context, targetId int64, voteValue int16) (int64, error)
}

// IEngagementTargetRepository defines database operations for Engagement Targets
type IEngagementTargetRepository interface {
	GetByExternalIdAndType(ctx context.Context, externalTargetId int64, targetType string) (*domain.EngagementTarget, error)
	Create(ctx context.Context, target *domain.EngagementTarget) error
}

// IEngagementAccountRepository defines database operations for Engagement Accounts
type IEngagementAccountRepository interface {
	GetByUserId(ctx context.Context, userId int64) (*domain.EngagementAccount, error)
	GetById(ctx context.Context, accountId int64) (*domain.EngagementAccount, error)
	Create(ctx context.Context, account *domain.EngagementAccount) error
	Update(ctx context.Context, account *domain.EngagementAccount) error
	UpdateScore(ctx context.Context, accountId int64, delta int) (*domain.EngagementAccount, error)
}

// IReputationRuleRepository defines database operations for Reputation Rules (UC29.1, UC29.2)
type IReputationRuleRepository interface {
	GetById(ctx context.Context, id int64) (*domain.ReputationRule, error)
	GetByCode(ctx context.Context, code string) (*domain.ReputationRule, error)
	List(ctx context.Context, params domain.ReputationRulesListParams) ([]domain.ReputationRule, int64, error)
	ListActive(ctx context.Context) ([]domain.ReputationRule, error)
	Create(ctx context.Context, rule *domain.ReputationRule) error
	Update(ctx context.Context, rule *domain.ReputationRule) error
}

// IReputationTransactionRepository defines database operations for Reputation Transactions
type IReputationTransactionRepository interface {
	Create(ctx context.Context, tx *domain.ReputationTransaction) error
	GetTodayPointsByRule(ctx context.Context, accountId int64, ruleId int64, startOfDay time.Time) (int, error)
	CheckDuplicateVote(ctx context.Context, voteId int64) (bool, error)
	CheckDuplicateSource(ctx context.Context, accountId int64, ruleId int64, sourceType string, sourceId int64) (bool, error)
	ListByAccountId(ctx context.Context, accountId int64, limit int, offset int) ([]domain.ReputationTransaction, int64, error)
}

// IBadgeRepository defines database operations for Badges
type IBadgeRepository interface {
	GetById(ctx context.Context, badgeId int64) (*domain.Badge, error)
	GetByCode(ctx context.Context, badgeCode string) (*domain.Badge, error)
	List(ctx context.Context, params domain.BadgeListParams) ([]domain.Badge, int64, error)
	ListActive(ctx context.Context) ([]domain.Badge, error)
	Create(ctx context.Context, badge *domain.Badge) error
	Update(ctx context.Context, badge *domain.Badge) error
	Delete(ctx context.Context, badgeId int64) error
}

// IUserBadgeRepository defines database operations for User Badges
type IUserBadgeRepository interface {
	Create(ctx context.Context, userBadge *domain.UserBadge) error
	GetById(ctx context.Context, userBadgeId int64) (*domain.UserBadge, error)
	GetByAccountAndBadge(ctx context.Context, accountId int64, badgeId int64) (*domain.UserBadge, error)
	ListActiveByAccountId(ctx context.Context, accountId int64) ([]domain.UserBadge, error)
	Revoke(ctx context.Context, userBadgeId int64, revokedAt time.Time) error
	CountByBadgeId(ctx context.Context, badgeId int64) (int64, error)
}

// IFollowRepository defines database operations for Follows
type IFollowRepository interface {
	Follow(ctx context.Context, accountId int64, targetId int64) error
	Unfollow(ctx context.Context, accountId int64, targetId int64) error
	IsFollowing(ctx context.Context, accountId int64, targetId int64) (bool, error)
	GetFollowersCount(ctx context.Context, targetId int64) (int64, error)
	GetFollowingCount(ctx context.Context, accountId int64) (int64, error)
	GetFollowers(ctx context.Context, targetId int64, page int, pageSize int) ([]domain.FollowUserItem, int64, error)
	GetFollowing(ctx context.Context, accountId int64, page int, pageSize int) ([]domain.FollowUserItem, int64, error)
}
