package main

import (
	"context"
	"fmt"
	"log"
	"net/http"
	"os"
	"os/signal"
	"syscall"
	"time"

	"github.com/fhub/interaction-service/internal/adapters/handlers"
	"github.com/fhub/interaction-service/internal/adapters/messaging"
	"github.com/fhub/interaction-service/internal/adapters/repositories"
	"github.com/fhub/interaction-service/internal/config"
	"github.com/fhub/interaction-service/internal/core/services"
	"github.com/fhub/interaction-service/pkg/logger"
)

func main() {
	logger.InitLogger()
	logger.Info("Starting interaction-service...")

	cfg := config.LoadConfig()

	// Initialize database with GORM
	db, err := config.ConnectDatabase(cfg)
	if err != nil {
		logger.Warn(fmt.Sprintf("Warning: could not connect to PostgreSQL: %v. Server will continue...", err))
	} else {
		// Auto-migrate domain entities into the dedicated schema
		if err := config.AutoMigrate(db); err != nil {
			logger.Warn(fmt.Sprintf("AutoMigrate warning for interaction-service: %v", err))
		} else {
			logger.Info("Successfully auto-migrated schema tables for interaction-service")
		}
	}

	// 1. Initialize Event Bus for System Background Functions
	bus := messaging.NewInMemoryEventBus(1000)

	// 2. Initialize Repositories & Services
	var badgeService = services.NewBadgeService(nil, nil, nil)
	var reputationService = services.NewReputationService(nil, nil, nil, nil, nil)

	if db != nil {
		accountRepo := repositories.NewEngagementAccountRepository(db)
		badgeRepo := repositories.NewBadgeRepository(db)
		userBadgeRepo := repositories.NewUserBadgeRepository(db)
		ruleRepo := repositories.NewReputationRuleRepository(db)
		txRepo := repositories.NewReputationTransactionRepository(db)

		badgeService = services.NewBadgeService(badgeRepo, userBadgeRepo, accountRepo)
		reputationService = services.NewReputationService(ruleRepo, txRepo, accountRepo, badgeService, bus)
	}

	// 3. Start System Background Workers
	workerCtx, workerCancel := context.WithCancel(context.Background())
	defer workerCancel()
	if err := messaging.StartIdentityConsumer(workerCtx, db); err != nil {
		logger.Fatal(fmt.Sprintf("Identity consumer startup failed: %v", err))
	}

	// 19.7 Karma Calculation & Event Processor [SYSTEM]
	karmaWorker := messaging.NewKarmaEventProcessor(bus, reputationService, 3)
	karmaWorker.Start(workerCtx)

	// 19.8 Automated Badge Evaluator [SYSTEM]
	badgeWorker := messaging.NewBadgeEvaluatorWorker(bus, badgeService, 2)
	badgeWorker.Start(workerCtx)

	// 4. Setup HTTP Router & Server
	router := handlers.SetupRouter(db, bus, reputationService, badgeService, nil)

	server := &http.Server{
		Addr:         ":" + cfg.Port,
		Handler:      router,
		ReadTimeout:  15 * time.Second,
		WriteTimeout: 15 * time.Second,
	}

	go func() {
		logger.Info(fmt.Sprintf("Server is running on port %s", cfg.Port))
		if err := server.ListenAndServe(); err != nil && err != http.ErrServerClosed {
			logger.Fatal(fmt.Sprintf("ListenAndServe failed: %v", err))
		}
	}()

	quit := make(chan os.Signal, 1)
	signal.Notify(quit, syscall.SIGINT, syscall.SIGTERM)
	<-quit
	logger.Info("Shutting down server and background workers...")

	// Stop background workers
	workerCancel()
	karmaWorker.Stop()
	badgeWorker.Stop()
	bus.Close()

	ctx, cancel := context.WithTimeout(context.Background(), 5*time.Second)
	defer cancel()

	if err := server.Shutdown(ctx); err != nil {
		log.Fatalf("Server forced to shutdown: %v", err)
	}

	logger.Info("interaction-service stopped gracefully")
}
