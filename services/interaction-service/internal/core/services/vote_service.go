package services

import (
	"context"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
)

// voteService triển khai các nghiệp vụ bình chọn (upvote/downvote) và thống kê vote
type voteService struct {
	voteRepo    ports.IVoteRepository
	targetRepo  ports.IEngagementTargetRepository
	accountRepo ports.IEngagementAccountRepository
}

// NewVoteService khởi tạo voteService với các repository cần thiết
func NewVoteService(
	vr ports.IVoteRepository,
	ar ports.IEngagementAccountRepository,
	tr ports.IEngagementTargetRepository,
) ports.IVoteService {
	return &voteService{
		voteRepo:    vr,
		accountRepo: ar,
		targetRepo:  tr,
	}
}

// getOrCreateAccount lấy tài khoản tương tác theo userId hoặc tự tạo mới nếu chưa có
func (s *voteService) getOrCreateAccount(ctx context.Context, userId int64) (*domain.EngagementAccount, error) {
	account, err := s.accountRepo.GetByUserId(ctx, userId)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if account == nil {
		account = &domain.EngagementAccount{
			UserId:          userId,
			ReputationScore: 0,
			IsActive:        true,
			CreatedAt:       time.Now(),
			UpdatedAt:       time.Now(),
		}
		if err := s.accountRepo.Create(ctx, account); err != nil {
			return nil, domain.ErrInternal
		}
	}
	return account, nil
}

// getOrCreateTarget lấy đối tượng nội dung mục tiêu hoặc tự tạo mới nếu chưa tồn tại
func (s *voteService) getOrCreateTarget(ctx context.Context, targetType string, externalTargetId int64, ownerUserId *int64) (*domain.EngagementTarget, error) {
	target, err := s.targetRepo.GetByExternalIdAndType(ctx, externalTargetId, targetType)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if target == nil {
		target = &domain.EngagementTarget{
			TargetType:       targetType,
			ExternalTargetId: externalTargetId,
			OwnerUserId:      ownerUserId,
			IsActive:         true,
			CreatedAt:        time.Now(),
			UpdatedAt:        time.Now(),
		}
		if err := s.targetRepo.Create(ctx, target); err != nil {
			return nil, domain.ErrInternal
		}
	}
	return target, nil
}

// mapVote chuyển đổi entity Vote sang DTO VoteResponse
func mapVote(v *domain.Vote, targetType string, externalTargetId int64) *domain.VoteResponse {
	return &domain.VoteResponse{
		VoteId:     v.VoteId,
		TargetType: targetType,
		TargetId:   externalTargetId,
		VoteValue:  v.VoteValue,
		RevokedAt:  v.RevokedAt,
		CreatedAt:  v.CreatedAt,
		UpdatedAt:  v.UpdatedAt,
	}
}

// GetUserVoteHistory lấy lịch sử các lượt vote của người dùng
func (s *voteService) GetUserVoteHistory(ctx context.Context, userId int64) ([]domain.Vote, error) {
	account, err := s.accountRepo.GetByUserId(ctx, userId)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if account == nil {
		return []domain.Vote{}, nil
	}
	return s.voteRepo.GetVotesByAccountId(ctx, account.EngagementAccountId)
}

// ProcessVote xử lý thao tác vote theo cơ chế toggle (tạo mới, khôi phục, hủy khi trùng giá trị, hoặc đổi chiều vote)
func (s *voteService) ProcessVote(ctx context.Context, userId int64, req domain.ProcessVoteRequest) (*domain.VoteResponse, error) {
	// Kiểm tra tính hợp lệ của dữ liệu đầu vào
	if err := domain.ValidateProcessVoteRequest(&req); err != nil {
		return nil, err
	}
	// Chống tự vote nội dung của chính mình (BR-40, BR-79, CR-04)
	if req.OwnerUserId != nil && *req.OwnerUserId > 0 && *req.OwnerUserId == userId {
		return nil, domain.ErrSelfVoteNotAllowed
	}
	targetType, _ := domain.NormalizeVoteTargetType(req.TargetType)

	account, err := s.getOrCreateAccount(ctx, userId)
	if err != nil {
		return nil, err
	}
	if !account.IsActive {
		return nil, domain.ErrAccountDeactivated
	}

	target, err := s.getOrCreateTarget(ctx, targetType, req.TargetId, req.OwnerUserId)
	if err != nil {
		return nil, err
	}
	if target.OwnerUserId != nil && *target.OwnerUserId > 0 && *target.OwnerUserId == userId {
		return nil, domain.ErrSelfVoteNotAllowed
	}

	existing, err := s.voteRepo.GetByAccountAndTarget(ctx, account.EngagementAccountId, target.EngagementTargetId)
	if err != nil {
		return nil, domain.ErrInternal
	}

	now := time.Now()

	if existing == nil {
		// Chưa từng vote -> tạo bản ghi vote mới
		vote := &domain.Vote{
			EngagementTargetId:  target.EngagementTargetId,
			EngagementAccountId: account.EngagementAccountId,
			VoteValue:           req.VoteValue,
			CreatedAt:           now,
			UpdatedAt:           now,
		}
		if err := s.voteRepo.Create(ctx, vote); err != nil {
			return nil, domain.ErrInternal
		}
		return mapVote(vote, targetType, req.TargetId), nil
	}

	if existing.RevokedAt != nil {
		// Đã hủy trước đó -> kích hoạt lại với giá trị mới
		existing.RevokedAt = nil
		existing.VoteValue = req.VoteValue
		existing.UpdatedAt = now
		if err := s.voteRepo.UpdateVote(ctx, existing); err != nil {
			return nil, domain.ErrInternal
		}
		return mapVote(existing, targetType, req.TargetId), nil
	}

	// Đang có vote hiệu lực
	if existing.VoteValue == req.VoteValue {
		// Vote lại cùng chiều -> hủy vote (toggle off)
		existing.RevokedAt = &now
		existing.UpdatedAt = now
		if err := s.voteRepo.UpdateVote(ctx, existing); err != nil {
			return nil, domain.ErrInternal
		}
		return mapVote(existing, targetType, req.TargetId), nil
	}

	// Vote khác chiều -> chuyển đổi hướng vote
	existing.VoteValue = req.VoteValue
	existing.UpdatedAt = now
	if err := s.voteRepo.UpdateVote(ctx, existing); err != nil {
		return nil, domain.ErrInternal
	}
	return mapVote(existing, targetType, req.TargetId), nil
}

// RemoveVote thu hồi vote đang hoạt động của người dùng trên một đối tượng
func (s *voteService) RemoveVote(ctx context.Context, userId int64, targetType string, targetId int64) error {
	canonicalType, err := domain.NormalizeVoteTargetType(targetType)
	if err != nil {
		return err
	}
	if targetId <= 0 {
		return domain.ErrInvalidInput
	}

	account, err := s.accountRepo.GetByUserId(ctx, userId)
	if err != nil {
		return domain.ErrInternal
	}
	if account == nil {
		return domain.ErrNotFound
	}

	target, err := s.targetRepo.GetByExternalIdAndType(ctx, targetId, canonicalType)
	if err != nil {
		return domain.ErrInternal
	}
	if target == nil {
		return domain.ErrNotFound
	}

	existing, err := s.voteRepo.GetByAccountAndTarget(ctx, account.EngagementAccountId, target.EngagementTargetId)
	if err != nil {
		return domain.ErrInternal
	}
	if existing == nil || existing.RevokedAt != nil {
		return domain.ErrNotFound
	}

	now := time.Now()
	existing.RevokedAt = &now
	existing.UpdatedAt = now
	if err := s.voteRepo.UpdateVote(ctx, existing); err != nil {
		return domain.ErrInternal
	}
	return nil
}

// GetVoteStats thống kê tổng upvote, downvote, điểm ròng và trạng thái vote của người gọi
func (s *voteService) GetVoteStats(ctx context.Context, userId int64, targetType string, targetId int64) (*domain.VoteStatsResponse, error) {
	canonicalType, err := domain.NormalizeVoteTargetType(targetType)
	if err != nil {
		return nil, err
	}
	if targetId <= 0 {
		return nil, domain.ErrInvalidInput
	}

	target, err := s.targetRepo.GetByExternalIdAndType(ctx, targetId, canonicalType)
	if err != nil {
		return nil, domain.ErrInternal
	}
	// Chưa có bản ghi đối tượng nghĩa là chưa có lượt vote nào -> trả về 0
	if target == nil {
		return &domain.VoteStatsResponse{
			TargetType:    canonicalType,
			TargetId:      targetId,
			UpvoteCount:   0,
			DownvoteCount: 0,
			NetScore:      0,
			MyVoteValue:   nil,
		}, nil
	}

	upvotes, err := s.voteRepo.CountByTargetAndValue(ctx, target.EngagementTargetId, 1)
	if err != nil {
		return nil, domain.ErrInternal
	}
	downvotes, err := s.voteRepo.CountByTargetAndValue(ctx, target.EngagementTargetId, -1)
	if err != nil {
		return nil, domain.ErrInternal
	}

	stats := &domain.VoteStatsResponse{
		TargetType:    canonicalType,
		TargetId:      targetId,
		UpvoteCount:   upvotes,
		DownvoteCount: downvotes,
		NetScore:      upvotes - downvotes,
	}

	// Tra cứu vote hiện tại của người gọi nếu có tài khoản
	account, err := s.accountRepo.GetByUserId(ctx, userId)
	if err == nil && account != nil {
		myVote, vErr := s.voteRepo.GetByAccountAndTarget(ctx, account.EngagementAccountId, target.EngagementTargetId)
		if vErr == nil && myVote != nil && myVote.RevokedAt == nil {
			stats.MyVoteValue = &myVote.VoteValue
		}
	}

	return stats, nil
}
