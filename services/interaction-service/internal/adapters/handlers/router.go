package handlers

import (
	"encoding/json"
	"net/http"

	"github.com/fhub/interaction-service/internal/adapters/repositories"
	"github.com/fhub/interaction-service/internal/core/ports"
	"github.com/fhub/interaction-service/internal/core/services"
	"gorm.io/gorm"
)

func SetupRouter(
	db *gorm.DB,
	bus ports.IEventBus,
	reputationService ports.IReputationService,
	badgeService ports.IBadgeService,
	voteService ports.IVoteService,
) http.Handler {
	return SetupRouterWithBookmark(db, bus, reputationService, badgeService, voteService, nil)
}

func SetupRouterWithBookmark(
	db *gorm.DB,
	bus ports.IEventBus,
	reputationService ports.IReputationService,
	badgeService ports.IBadgeService,
	voteService ports.IVoteService,
	bookmarkService ports.IBookmarkService,
) http.Handler {
	mux := http.NewServeMux()

	healthHandler := func(w http.ResponseWriter, r *http.Request) {
		w.Header().Set("Content-Type", "application/json")
		w.WriteHeader(http.StatusOK)
		json.NewEncoder(w).Encode(map[string]string{
			"status":  "healthy",
			"service": "interaction-service",
		})
	}

	mux.HandleFunc("GET /health", healthHandler)
	mux.HandleFunc("GET /api/health/interaction", healthHandler)
	mux.HandleFunc("GET /api/interaction/health", healthHandler)

	var followService ports.IFollowService

	if db != nil {
		accountRepo := repositories.NewEngagementAccountRepository(db)
		targetRepo := repositories.NewEngagementTargetRepository(db)
		bookmarkRepo := repositories.NewBookmarkRepository(db)
		ruleRepo := repositories.NewReputationRuleRepository(db)
		txRepo := repositories.NewReputationTransactionRepository(db)
		badgeRepo := repositories.NewBadgeRepository(db)
		userBadgeRepo := repositories.NewUserBadgeRepository(db)
		voteRepo := repositories.NewVoteRepository(db)
		followRepo := repositories.NewFollowRepository(db)

		if bookmarkService == nil {
			bookmarkService = services.NewBookmarkService(bookmarkRepo, targetRepo, accountRepo)
		}
		if badgeService == nil {
			badgeService = services.NewBadgeService(badgeRepo, userBadgeRepo, accountRepo)
		}
		if reputationService == nil {
			reputationService = services.NewReputationService(ruleRepo, txRepo, accountRepo, badgeService, bus)
		}
		if voteService == nil {
			voteService = services.NewVoteService(voteRepo, accountRepo, targetRepo)
		}
		followService = services.NewFollowService(followRepo, targetRepo, accountRepo)
	}

	// 1. Bookmarks routes
	if bookmarkService != nil {
		bookmarkHandler := NewBookmarkHandler(bookmarkService)
		mux.HandleFunc("POST /api/bookmarks", bookmarkHandler.AddBookmark)
		mux.HandleFunc("DELETE /api/bookmarks/{id}", bookmarkHandler.RemoveBookmark)
		mux.HandleFunc("GET /api/bookmarks/filter", bookmarkHandler.ViewOrFilterBookmarks)
		mux.HandleFunc("GET /api/bookmarks", bookmarkHandler.ViewOrFilterBookmarks)
	}

	// 1.5 Votes routes
	if voteService != nil {
		voteHandler := NewVoteHandler(voteService)
		mux.HandleFunc("GET /api/interactions/me/votes", voteHandler.GetMyVotes)
		mux.HandleFunc("PUT /api/votes", voteHandler.ProcessVote)
		mux.HandleFunc("DELETE /api/votes/{targetType}/{targetId}", voteHandler.RemoveVote)
		mux.HandleFunc("GET /api/votes/stats/{targetType}/{targetId}", voteHandler.GetVoteStats)
	}

	// 2. Badges routes (19.8 & Reputation Rule Management)
	if badgeService != nil {
		badgeHandler := NewBadgeHandler(badgeService)
		mux.HandleFunc("GET /api/interactions/me/badges", badgeHandler.GetMyBadges)
		mux.HandleFunc("POST /api/badges/evaluate/{userId}", badgeHandler.EvaluateBadges)
		mux.HandleFunc("GET /api/users/{userId}/badges", badgeHandler.GetUserBadges)
		mux.HandleFunc("POST /api/admin/badges/award", badgeHandler.AwardManual)
		mux.HandleFunc("POST /api/badges/award", badgeHandler.AwardManual)
		mux.HandleFunc("POST /api/admin/badges/revoke/{userBadgeId}", badgeHandler.RevokeBadge)
		mux.HandleFunc("POST /api/badges/revoke/{userBadgeId}", badgeHandler.RevokeBadge)

		mux.HandleFunc("POST /api/admin/badges", badgeHandler.CreateBadge)
		mux.HandleFunc("POST /api/badges", badgeHandler.CreateBadge)
		mux.HandleFunc("GET /api/admin/badges", badgeHandler.ListBadges)
		mux.HandleFunc("GET /api/badges", badgeHandler.ListBadges)
		mux.HandleFunc("GET /api/admin/badges/{id}", badgeHandler.GetBadgeDetail)
		mux.HandleFunc("GET /api/badges/{id}", badgeHandler.GetBadgeDetail)
		mux.HandleFunc("PUT /api/admin/badges/{id}", badgeHandler.UpdateBadge)
		mux.HandleFunc("PUT /api/badges/{id}", badgeHandler.UpdateBadge)
		mux.HandleFunc("DELETE /api/admin/badges/{id}", badgeHandler.DeleteBadge)
		mux.HandleFunc("DELETE /api/badges/{id}", badgeHandler.DeleteBadge)
	}

	// 3. Reputation & Karma routes (19.7, UC29.1, UC29.2)
	if reputationService != nil {
		reputationHandler := NewReputationHandler(reputationService)
		mux.HandleFunc("POST /api/reputation/events", reputationHandler.ProcessEvent)
		mux.HandleFunc("GET /api/reputation/accounts/{userId}", reputationHandler.GetAccount)
		mux.HandleFunc("GET /api/reputation/history/{userId}", reputationHandler.GetHistory)

		mux.HandleFunc("GET /api/reputation/rules", reputationHandler.ListRules)
		mux.HandleFunc("GET /api/admin/reputation/rules", reputationHandler.ListRules)
		mux.HandleFunc("GET /api/reputation/rules/{id}", reputationHandler.GetRuleDetail)
		mux.HandleFunc("GET /api/admin/reputation/rules/{id}", reputationHandler.GetRuleDetail)
		mux.HandleFunc("POST /api/reputation/rules", reputationHandler.CreateRule)
		mux.HandleFunc("POST /api/admin/reputation/rules", reputationHandler.CreateRule)
		mux.HandleFunc("PUT /api/reputation/rules/{id}", reputationHandler.UpdateRule)
		mux.HandleFunc("PUT /api/admin/reputation/rules/{id}", reputationHandler.UpdateRule)

		// UC09.1 & UC09.2: Student Reputation Rules aliases
		mux.HandleFunc("GET /api/interactions/rules", reputationHandler.ListRules)
		mux.HandleFunc("GET /api/interactions/rules/{id}", reputationHandler.GetRuleDetail)
		mux.HandleFunc("GET /api/interactions/reputation/rules", reputationHandler.ListRules)
		mux.HandleFunc("GET /api/interactions/reputation/rules/{id}", reputationHandler.GetRuleDetail)
	}

	// 4. Follow routes
	if followService != nil {
		followHandler := NewFollowHandler(followService)
		mux.HandleFunc("POST /api/interactions/users/{id}/follow", followHandler.FollowUser)
		mux.HandleFunc("PUT /api/interactions/users/{id}/follow", followHandler.FollowUser)
		mux.HandleFunc("DELETE /api/interactions/users/{id}/follow", followHandler.UnfollowUser)
		mux.HandleFunc("GET /api/interactions/users/{id}/follow-status", followHandler.GetFollowStatus)
		mux.HandleFunc("GET /api/interactions/users/{id}/follow-stats", followHandler.GetFollowStats)
		mux.HandleFunc("GET /api/interactions/users/{id}/followers", followHandler.GetFollowers)
		mux.HandleFunc("GET /api/interactions/users/{id}/following", followHandler.GetFollowing)
	}

	return withCORS(mux)
}

func withCORS(next http.Handler) http.Handler {
	allowedOrigins := map[string]bool{
		"https://fhub.com.vn":        true,
		"https://ops.fhub.com.vn":    true,
		"http://localhost:5173":      true,
		"http://ops.localhost:5173":  true,
		"http://localhost:3000":      true,
	}

	return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		origin := r.Header.Get("Origin")
		if allowedOrigins[origin] || (len(origin) > 12 && origin[len(origin)-12:] == ".fhub.com.vn") {
			w.Header().Set("Access-Control-Allow-Origin", origin)
			w.Header().Set("Access-Control-Allow-Credentials", "true")
			w.Header().Set("Access-Control-Allow-Methods", "GET, POST, PUT, PATCH, DELETE, OPTIONS")
			w.Header().Set("Access-Control-Allow-Headers", "Content-Type, Authorization, X-User-Id, If-Match")
		}

		if r.Method == http.MethodOptions {
			w.WriteHeader(http.StatusOK)
			return
		}

		next.ServeHTTP(w, r)
	})
}
