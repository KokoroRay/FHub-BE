package services

import (
	"context"
	"strings"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
)

type reputationService struct {
	ruleRepo     ports.IReputationRuleRepository
	txRepo       ports.IReputationTransactionRepository
	accountRepo  ports.IEngagementAccountRepository
	badgeService ports.IBadgeService
	eventBus     ports.IEventBus
}

func NewReputationService(
	ruleRepo ports.IReputationRuleRepository,
	txRepo ports.IReputationTransactionRepository,
	accountRepo ports.IEngagementAccountRepository,
	badgeService ports.IBadgeService,
	eventBus ports.IEventBus,
) ports.IReputationService {
	return &reputationService{
		ruleRepo:     ruleRepo,
		txRepo:       txRepo,
		accountRepo:  accountRepo,
		badgeService: badgeService,
		eventBus:     eventBus,
	}
}

func (s *reputationService) getOrCreateAccount(ctx context.Context, userId int64) (*domain.EngagementAccount, error) {
	account, err := s.accountRepo.GetByUserId(ctx, userId)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if account == nil {
		account = &domain.EngagementAccount{
			UserId:          userId,
			ReputationScore: 0,
			IsActive:        true,
			CreatedAt:       time.Now().UTC(),
			UpdatedAt:       time.Now().UTC(),
		}
		if err := s.accountRepo.Create(ctx, account); err != nil {
			return nil, domain.ErrInternal
		}
	}
	return account, nil
}

func (s *reputationService) ProcessEvent(ctx context.Context, req domain.ProcessReputationEventRequest) (*domain.ReputationTransactionResponse, error) {
	if req.UserId <= 0 || strings.TrimSpace(req.RuleCode) == "" {
		return nil, domain.ErrInvalidInput
	}

	// 1. Resolve Engagement Account
	account, err := s.getOrCreateAccount(ctx, req.UserId)
	if err != nil {
		return nil, err
	}
	if !account.IsActive {
		return nil, domain.ErrAccountDeactivated
	}

	// 2. Fetch & Validate Reputation Rule
	rule, err := s.ruleRepo.GetByCode(ctx, req.RuleCode)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if rule == nil {
		return nil, domain.ErrRuleNotFound
	}
	if !rule.IsActive {
		return nil, domain.ErrRuleInactive
	}

	// 3. Idempotency & Duplicate Event Prevention
	if req.VoteId != nil && *req.VoteId > 0 {
		isDup, err := s.txRepo.CheckDuplicateVote(ctx, *req.VoteId)
		if err != nil {
			return nil, domain.ErrInternal
		}
		if isDup {
			return nil, domain.ErrDuplicateEvent
		}
	} else if req.SourceType != nil && req.SourceId != nil && *req.SourceId > 0 {
		isDup, err := s.txRepo.CheckDuplicateSource(ctx, account.EngagementAccountId, rule.ReputationRuleId, *req.SourceType, *req.SourceId)
		if err != nil {
			return nil, domain.ErrInternal
		}
		if isDup {
			return nil, domain.ErrDuplicateEvent
		}
	}

	// 4. Determine Effective Points Delta & Apply Daily Limit Capping
	pointsDelta := rule.PointsDelta
	if req.PointsDeltaOverride != nil {
		pointsDelta = *req.PointsDeltaOverride
	}

	// If positive gain and rule has a daily limit, enforce it
	if pointsDelta > 0 && rule.DailyLimit != nil && *rule.DailyLimit > 0 {
		startOfDay := time.Now().UTC().Truncate(24 * time.Hour)
		todayEarned, err := s.txRepo.GetTodayPointsByRule(ctx, account.EngagementAccountId, rule.ReputationRuleId, startOfDay)
		if err != nil {
			return nil, domain.ErrInternal
		}

		if todayEarned >= *rule.DailyLimit {
			return nil, domain.ErrDailyLimitExceeded
		}

		if todayEarned+pointsDelta > *rule.DailyLimit {
			pointsDelta = *rule.DailyLimit - todayEarned
		}
	}

	// 5. Atomic Update of Karma Score
	updatedAccount, err := s.accountRepo.UpdateScore(ctx, account.EngagementAccountId, pointsDelta)
	if err != nil {
		return nil, domain.ErrInternal
	}

	// 6. Record Reputation Transaction
	description := req.Description
	if description == nil || strings.TrimSpace(*description) == "" {
		desc := rule.RuleName
		description = &desc
	}

	now := time.Now().UTC()
	txRecord := &domain.ReputationTransaction{
		VoteId:              req.VoteId,
		ReputationRuleId:    rule.ReputationRuleId,
		EngagementAccountId: account.EngagementAccountId,
		SourceType:          req.SourceType,
		SourceId:            req.SourceId,
		PointsDelta:         pointsDelta,
		Description:         description,
		CreatedAt:           now,
	}

	if err := s.txRepo.Create(ctx, txRecord); err != nil {
		return nil, domain.ErrInternal
	}

	// 7. Cascade Automated Badge Evaluator (System Worker 19.8)
	if s.eventBus != nil {
		_ = s.eventBus.PublishBadgeEvaluation(ctx, req.UserId)
	} else if s.badgeService != nil {
		go func(uid int64) {
			evalCtx, cancel := context.WithTimeout(context.Background(), 10*time.Second)
			defer cancel()
			_, _ = s.badgeService.EvaluateAndAward(evalCtx, uid)
		}(req.UserId)
	}

	return &domain.ReputationTransactionResponse{
		TransactionId: txRecord.ReputationTransactionId,
		UserId:        req.UserId,
		AccountId:     account.EngagementAccountId,
		RuleCode:      rule.RuleCode,
		RuleName:      rule.RuleName,
		VoteId:        req.VoteId,
		SourceType:    req.SourceType,
		SourceId:      req.SourceId,
		PointsDelta:   pointsDelta,
		NewReputation: updatedAccount.ReputationScore,
		Description:   description,
		CreatedAt:     txRecord.CreatedAt,
	}, nil
}

func (s *reputationService) GetAccountByUserId(ctx context.Context, userId int64) (*domain.EngagementAccountResponse, error) {
	if userId <= 0 {
		return nil, domain.ErrInvalidInput
	}
	account, err := s.getOrCreateAccount(ctx, userId)
	if err != nil {
		return nil, err
	}
	return &domain.EngagementAccountResponse{
		AccountId:       account.EngagementAccountId,
		UserId:          account.UserId,
		ReputationScore: account.ReputationScore,
		IsActive:        account.IsActive,
		CreatedAt:       account.CreatedAt,
		UpdatedAt:       account.UpdatedAt,
	}, nil
}

func (s *reputationService) GetHistory(ctx context.Context, userId int64, limit int, offset int) (*domain.ReputationHistoryResponse, error) {
	if userId <= 0 {
		return nil, domain.ErrInvalidInput
	}
	if limit <= 0 {
		limit = 20
	}
	if limit > 100 {
		limit = 100
	}
	if offset < 0 {
		offset = 0
	}

	account, err := s.accountRepo.GetByUserId(ctx, userId)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if account == nil {
		return &domain.ReputationHistoryResponse{
			UserId:       userId,
			CurrentScore: 0,
			Total:        0,
			Transactions: []domain.ReputationTransactionResponse{},
		}, nil
	}

	txs, total, err := s.txRepo.ListByAccountId(ctx, account.EngagementAccountId, limit, offset)
	if err != nil {
		return nil, domain.ErrInternal
	}

	items := make([]domain.ReputationTransactionResponse, 0, len(txs))
	for _, tx := range txs {
		ruleCode := ""
		ruleName := ""
		if tx.ReputationRule != nil {
			ruleCode = tx.ReputationRule.RuleCode
			ruleName = tx.ReputationRule.RuleName
		}
		items = append(items, domain.ReputationTransactionResponse{
			TransactionId: tx.ReputationTransactionId,
			UserId:        userId,
			AccountId:     account.EngagementAccountId,
			RuleCode:      ruleCode,
			RuleName:      ruleName,
			VoteId:        tx.VoteId,
			SourceType:    tx.SourceType,
			SourceId:      tx.SourceId,
			PointsDelta:   tx.PointsDelta,
			NewReputation: account.ReputationScore,
			Description:   tx.Description,
			CreatedAt:     tx.CreatedAt,
			ReversedAt:    tx.ReversedAt,
		})
	}

	return &domain.ReputationHistoryResponse{
		UserId:       userId,
		CurrentScore: account.ReputationScore,
		Total:        total,
		Transactions: items,
	}, nil
}

func (s *reputationService) CreateRule(ctx context.Context, req domain.CreateReputationRuleRequest) (*domain.ReputationRuleResponse, error) {
	if strings.TrimSpace(req.RuleCode) == "" && strings.TrimSpace(req.ActionCode) != "" {
		req.RuleCode = req.ActionCode
	}
	if strings.TrimSpace(req.RuleName) == "" && strings.TrimSpace(req.ActionName) != "" {
		req.RuleName = req.ActionName
	}
	if strings.TrimSpace(req.EventType) == "" && strings.TrimSpace(req.Category) != "" {
		req.EventType = req.Category
	}
	if req.PointsDelta == 0 && req.PointDelta != 0 {
		req.PointsDelta = req.PointDelta
	}
	if req.DailyLimit == nil && req.DailyCap != nil {
		req.DailyLimit = req.DailyCap
	}

	if strings.TrimSpace(req.RuleCode) == "" || strings.TrimSpace(req.RuleName) == "" || strings.TrimSpace(req.EventType) == "" {
		return nil, domain.ErrInvalidInput
	}

	existing, err := s.ruleRepo.GetByCode(ctx, req.RuleCode)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if existing != nil {
		return nil, domain.ErrRuleAlreadyExists
	}

	isActive := true
	if req.IsActive != nil {
		isActive = *req.IsActive
	}

	now := time.Now().UTC()
	rule := &domain.ReputationRule{
		RuleCode:    strings.ToUpper(strings.TrimSpace(req.RuleCode)),
		RuleName:    strings.TrimSpace(req.RuleName),
		EventType:   strings.ToUpper(strings.TrimSpace(req.EventType)),
		PointsDelta: req.PointsDelta,
		DailyLimit:  req.DailyLimit,
		Description: req.Description,
		IsActive:    isActive,
		CreatedAt:   now,
		UpdatedAt:   now,
	}

	if err := s.ruleRepo.Create(ctx, rule); err != nil {
		return nil, domain.ErrInternal
	}

	return &domain.ReputationRuleResponse{
		RuleId:           rule.ReputationRuleId,
		RuleCode:         rule.RuleCode,
		RuleName:         rule.RuleName,
		EventType:        rule.EventType,
		PointsDelta:      rule.PointsDelta,
		DailyLimit:       rule.DailyLimit,
		Description:      rule.Description,
		IsActive:         rule.IsActive,
		CreatedByStaffId: rule.CreatedByStaffId,
		UpdatedByStaffId: rule.UpdatedByStaffId,
		CreatedAt:        rule.CreatedAt,
		UpdatedAt:        rule.UpdatedAt,
	}, nil
}

func (s *reputationService) UpdateRule(ctx context.Context, ruleId int64, req domain.UpdateReputationRuleRequest) (*domain.ReputationRuleResponse, error) {
	if strings.TrimSpace(req.RuleName) == "" && strings.TrimSpace(req.ActionName) != "" {
		req.RuleName = req.ActionName
	}
	if strings.TrimSpace(req.EventType) == "" && strings.TrimSpace(req.Category) != "" {
		req.EventType = req.Category
	}
	if req.PointsDelta == 0 && req.PointDelta != 0 {
		req.PointsDelta = req.PointDelta
	}
	if req.DailyLimit == nil && req.DailyCap != nil {
		req.DailyLimit = req.DailyCap
	}

	if ruleId <= 0 || strings.TrimSpace(req.RuleName) == "" || strings.TrimSpace(req.EventType) == "" {
		return nil, domain.ErrInvalidInput
	}

	rule, err := s.ruleRepo.GetById(ctx, ruleId)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if rule == nil {
		return nil, domain.ErrRuleNotFound
	}

	rule.RuleName = strings.TrimSpace(req.RuleName)
	rule.EventType = strings.ToUpper(strings.TrimSpace(req.EventType))
	rule.PointsDelta = req.PointsDelta
	rule.DailyLimit = req.DailyLimit
	rule.Description = req.Description
	if req.IsActive != nil {
		rule.IsActive = *req.IsActive
	}
	rule.UpdatedAt = time.Now().UTC()

	if err := s.ruleRepo.Update(ctx, rule); err != nil {
		return nil, domain.ErrInternal
	}

	return &domain.ReputationRuleResponse{
		RuleId:           rule.ReputationRuleId,
		RuleCode:         rule.RuleCode,
		RuleName:         rule.RuleName,
		EventType:        rule.EventType,
		PointsDelta:      rule.PointsDelta,
		DailyLimit:       rule.DailyLimit,
		Description:      rule.Description,
		IsActive:         rule.IsActive,
		CreatedByStaffId: rule.CreatedByStaffId,
		UpdatedByStaffId: rule.UpdatedByStaffId,
		CreatedAt:        rule.CreatedAt,
		UpdatedAt:        rule.UpdatedAt,
	}, nil
}

func (s *reputationService) ListRules(ctx context.Context, params domain.ReputationRulesListParams) (*domain.PagedReputationRulesResult, error) {
	// Normalize pagination defaults
	if params.Page < 1 {
		params.Page = 1
	}
	if params.PageSize < 1 {
		params.PageSize = 20
	}
	if params.PageSize > 100 {
		params.PageSize = 100
	}

	rules, total, err := s.ruleRepo.List(ctx, params)
	if err != nil {
		return nil, domain.ErrInternal
	}

	data := make([]domain.ReputationRuleResponse, 0, len(rules))
	for _, r := range rules {
		data = append(data, domain.ReputationRuleResponse{
			RuleId:           r.ReputationRuleId,
			RuleCode:         r.RuleCode,
			RuleName:         r.RuleName,
			EventType:        r.EventType,
			PointsDelta:      r.PointsDelta,
			DailyLimit:       r.DailyLimit,
			Description:      r.Description,
			IsActive:         r.IsActive,
			CreatedByStaffId: r.CreatedByStaffId,
			UpdatedByStaffId: r.UpdatedByStaffId,
			CreatedAt:        r.CreatedAt,
			UpdatedAt:        r.UpdatedAt,
		})
	}

	return &domain.PagedReputationRulesResult{
		Data:     data,
		Total:    total,
		Page:     params.Page,
		PageSize: params.PageSize,
	}, nil
}

func (s *reputationService) GetRuleById(ctx context.Context, id int64) (*domain.ReputationRuleResponse, error) {
	if id <= 0 {
		return nil, domain.ErrInvalidInput
	}
	r, err := s.ruleRepo.GetById(ctx, id)
	if err != nil {
		return nil, domain.ErrInternal
	}
	if r == nil {
		return nil, domain.ErrRuleNotFound
	}
	return &domain.ReputationRuleResponse{
		RuleId:           r.ReputationRuleId,
		RuleCode:         r.RuleCode,
		RuleName:         r.RuleName,
		EventType:        r.EventType,
		PointsDelta:      r.PointsDelta,
		DailyLimit:       r.DailyLimit,
		Description:      r.Description,
		IsActive:         r.IsActive,
		CreatedByStaffId: r.CreatedByStaffId,
		UpdatedByStaffId: r.UpdatedByStaffId,
		CreatedAt:        r.CreatedAt,
		UpdatedAt:        r.UpdatedAt,
	}, nil
}
