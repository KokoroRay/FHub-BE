package ports

import (
	"context"

	"github.com/fhub/interaction-service/internal/core/domain"
)

// IBookmarkService defines the use cases for bookmark management
type IBookmarkService interface {
	AddBookmark(ctx context.Context, userId int64, req domain.AddBookmarkRequest) (*domain.BookmarkResponse, error)
	RemoveBookmark(ctx context.Context, userId int64, bookmarkId int64) error
	ViewBookmarksList(ctx context.Context, userId int64) ([]domain.BookmarkResponse, error)
	FilterBookmarksByType(ctx context.Context, userId int64, targetType string) ([]domain.BookmarkResponse, error)
}

// IVoteService defines the use cases for votes
type IVoteService interface {
	GetUserVoteHistory(ctx context.Context, userId int64) ([]domain.Vote, error)
	// ProcessVote casts or changes a vote. Voting the same value twice toggles the vote off.
	ProcessVote(ctx context.Context, userId int64, req domain.ProcessVoteRequest) (*domain.VoteResponse, error)
	// RemoveVote revokes an active vote identified by target type and external target ID.
	RemoveVote(ctx context.Context, userId int64, targetType string, targetId int64) error
	// GetVoteStats returns aggregated vote counts for a target, including the caller's current vote.
	GetVoteStats(ctx context.Context, userId int64, targetType string, targetId int64) (*domain.VoteStatsResponse, error)
}

// IReputationService defines the use cases for reputation management (19.7, UC29.1, UC29.2)
type IReputationService interface {
	// 19.7 Process Reputation Event & Update Karma
	ProcessEvent(ctx context.Context, req domain.ProcessReputationEventRequest) (*domain.ReputationTransactionResponse, error)
	GetAccountByUserId(ctx context.Context, userId int64) (*domain.EngagementAccountResponse, error)
	GetHistory(ctx context.Context, userId int64, limit int, offset int) (*domain.ReputationHistoryResponse, error)

	// UC29.1 & UC29.2 Reputation Rule Management
	CreateRule(ctx context.Context, req domain.CreateReputationRuleRequest) (*domain.ReputationRuleResponse, error)
	UpdateRule(ctx context.Context, ruleId int64, req domain.UpdateReputationRuleRequest) (*domain.ReputationRuleResponse, error)
	ListRules(ctx context.Context, params domain.ReputationRulesListParams) (*domain.PagedReputationRulesResult, error)
	GetRuleById(ctx context.Context, id int64) (*domain.ReputationRuleResponse, error)
}

// IBadgeService defines the use cases for badge evaluation and award (19.8)
type IBadgeService interface {
	// 19.8 Evaluate Badge Criteria & Award Achievement Badge
	EvaluateAndAward(ctx context.Context, userId int64) (*domain.BadgeEvaluationResult, error)
	AwardManual(ctx context.Context, adminId int64, req domain.AwardBadgeRequest) (*domain.UserBadgeResponse, error)
	RevokeBadge(ctx context.Context, adminId int64, req domain.RevokeBadgeRequest) error
	GetUserBadges(ctx context.Context, userId int64) ([]domain.UserBadgeResponse, error)

	// Badge definition management
	CreateBadge(ctx context.Context, req domain.CreateBadgeRequest) (*domain.BadgeResponse, error)
	UpdateBadge(ctx context.Context, badgeId int64, req domain.UpdateBadgeRequest) (*domain.BadgeResponse, error)
	DeleteBadge(ctx context.Context, badgeId int64) error
	GetBadgeById(ctx context.Context, badgeId int64) (*domain.BadgeResponse, error)
	ListBadges(ctx context.Context, params domain.BadgeListParams) (*domain.PagedBadgesResult, error)
}

// IFollowService defines the use cases for user follow / unfollow
type IFollowService interface {
	FollowUser(ctx context.Context, currentUserId int64, targetUserId int64) error
	UnfollowUser(ctx context.Context, currentUserId int64, targetUserId int64) error
	GetFollowStatus(ctx context.Context, currentUserId int64, targetUserId int64) (*domain.FollowStatusResponse, error)
	GetFollowStats(ctx context.Context, currentUserId int64, targetUserId int64) (*domain.FollowStatsResponse, error)
	GetFollowers(ctx context.Context, targetUserId int64, page int, pageSize int) (*domain.FollowListResponse, error)
	GetFollowing(ctx context.Context, targetUserId int64, page int, pageSize int) (*domain.FollowListResponse, error)
}
