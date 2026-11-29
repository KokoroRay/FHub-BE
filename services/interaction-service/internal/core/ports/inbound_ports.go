package ports

import (
	"context"

	"github.com/fhub/interaction-service/internal/core/domain"
)

// IBookmarkService định nghĩa các nghiệp vụ quản lý bookmark
type IBookmarkService interface {
	AddBookmark(ctx context.Context, userId int64, req domain.AddBookmarkRequest) (*domain.BookmarkResponse, error)
	RemoveBookmark(ctx context.Context, userId int64, bookmarkId int64) error
	ViewBookmarksList(ctx context.Context, userId int64) ([]domain.BookmarkResponse, error)
	FilterBookmarksByType(ctx context.Context, userId int64, targetType string) ([]domain.BookmarkResponse, error)
}

// IVoteService định nghĩa các nghiệp vụ bình chọn (vote)
type IVoteService interface {
	GetUserVoteHistory(ctx context.Context, userId int64) ([]domain.Vote, error)
	// ProcessVote tạo mới hoặc cập nhật vote; vote lại cùng giá trị sẽ tự hủy vote
	ProcessVote(ctx context.Context, userId int64, req domain.ProcessVoteRequest) (*domain.VoteResponse, error)
	// RemoveVote thu hồi vote đang hoạt động theo loại và ID đối tượng
	RemoveVote(ctx context.Context, userId int64, targetType string, targetId int64) error
	// GetVoteStats trả về thống kê lượt vote của đối tượng và trạng thái vote của người gọi
	GetVoteStats(ctx context.Context, userId int64, targetType string, targetId int64) (*domain.VoteStatsResponse, error)
}

// IReputationService định nghĩa các nghiệp vụ quản lý điểm uy tín (Karma) và quy tắc tính điểm
type IReputationService interface {
	// Xử lý sự kiện uy tín và cập nhật điểm Karma
	ProcessEvent(ctx context.Context, req domain.ProcessReputationEventRequest) (*domain.ReputationTransactionResponse, error)
	GetAccountByUserId(ctx context.Context, userId int64) (*domain.EngagementAccountResponse, error)
	GetHistory(ctx context.Context, userId int64, limit int, offset int) (*domain.ReputationHistoryResponse, error)

	// Quản lý quy tắc tính điểm Karma
	CreateRule(ctx context.Context, req domain.CreateReputationRuleRequest) (*domain.ReputationRuleResponse, error)
	UpdateRule(ctx context.Context, ruleId int64, req domain.UpdateReputationRuleRequest) (*domain.ReputationRuleResponse, error)
	ListRules(ctx context.Context, params domain.ReputationRulesListParams) (*domain.PagedReputationRulesResult, error)
	GetRuleById(ctx context.Context, id int64) (*domain.ReputationRuleResponse, error)
}

// IBadgeService định nghĩa các nghiệp vụ đánh giá, trao và quản lý huy hiệu (Badge)
type IBadgeService interface {
	// Đánh giá tiêu chí và tự động trao Badge cho người dùng
	EvaluateAndAward(ctx context.Context, userId int64) (*domain.BadgeEvaluationResult, error)
	AwardManual(ctx context.Context, adminId int64, req domain.AwardBadgeRequest) (*domain.UserBadgeResponse, error)
	RevokeBadge(ctx context.Context, adminId int64, req domain.RevokeBadgeRequest) error
	GetUserBadges(ctx context.Context, userId int64) ([]domain.UserBadgeResponse, error)

	// Quản lý định nghĩa Badge
	CreateBadge(ctx context.Context, req domain.CreateBadgeRequest) (*domain.BadgeResponse, error)
	UpdateBadge(ctx context.Context, badgeId int64, req domain.UpdateBadgeRequest) (*domain.BadgeResponse, error)
	DeleteBadge(ctx context.Context, badgeId int64) error
	GetBadgeById(ctx context.Context, badgeId int64) (*domain.BadgeResponse, error)
	ListBadges(ctx context.Context, params domain.BadgeListParams) (*domain.PagedBadgesResult, error)
}

// IFollowService định nghĩa các nghiệp vụ theo dõi và bỏ theo dõi người dùng
type IFollowService interface {
	FollowUser(ctx context.Context, currentUserId int64, targetUserId int64) error
	UnfollowUser(ctx context.Context, currentUserId int64, targetUserId int64) error
	GetFollowStatus(ctx context.Context, currentUserId int64, targetUserId int64) (*domain.FollowStatusResponse, error)
	GetFollowStats(ctx context.Context, currentUserId int64, targetUserId int64) (*domain.FollowStatsResponse, error)
	GetFollowers(ctx context.Context, targetUserId int64, page int, pageSize int) (*domain.FollowListResponse, error)
	GetFollowing(ctx context.Context, targetUserId int64, page int, pageSize int) (*domain.FollowListResponse, error)
}
