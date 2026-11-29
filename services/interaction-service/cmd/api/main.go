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

// main khởi tạo cấu hình, kết nối cơ sở dữ liệu, Event Bus, các Worker nền và chạy HTTP server
func main() {
	logger.InitLogger()
	logger.Info("Starting interaction-service...")

	cfg := config.LoadConfig()

	// Kết nối PostgreSQL với GORM và tự động migrate schema của service
	db, err := config.ConnectDatabase(cfg)
	if err != nil {
		logger.Warn(fmt.Sprintf("Warning: could not connect to PostgreSQL: %v. Server will continue...", err))
	} else {
		// Tự động migrate các entity vào schema riêng của interaction-service
		if err := config.AutoMigrate(db); err != nil {
			logger.Warn(fmt.Sprintf("AutoMigrate warning for interaction-service: %v", err))
		} else {
			logger.Info("Successfully auto-migrated schema tables for interaction-service")
		}
	}

	// 1. Khởi tạo Event Bus nội bộ cho các tác vụ xử lý bất đồng bộ
	bus := messaging.NewInMemoryEventBus(1000)

	// 2. Khởi tạo các Repository và Service nghiệp vụ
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

	// 3. Khởi chạy các Worker nền và Kafka Consumer đồng bộ tài khoản
	workerCtx, workerCancel := context.WithCancel(context.Background())
	defer workerCancel()
	if err := messaging.StartIdentityConsumer(workerCtx, db); err != nil {
		logger.Fatal(fmt.Sprintf("Identity consumer startup failed: %v", err))
	}

	// Worker xử lý sự kiện tương tác và tính điểm Karma
	karmaWorker := messaging.NewKarmaEventProcessor(bus, reputationService, 3)
	karmaWorker.Start(workerCtx)

	// Worker tự động đánh giá và trao Badge cho người dùng
	badgeWorker := messaging.NewBadgeEvaluatorWorker(bus, badgeService, 2)
	badgeWorker.Start(workerCtx)

	// 4. Thiết lập HTTP Router và khởi chạy HTTP server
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

	// Chờ tín hiệu dừng hệ thống để thực hiện graceful shutdown
	quit := make(chan os.Signal, 1)
	signal.Notify(quit, syscall.SIGINT, syscall.SIGTERM)
	<-quit
	logger.Info("Shutting down server and background workers...")

	// Dừng các Worker nền và đóng Event Bus
	workerCancel()
	karmaWorker.Stop()
	badgeWorker.Stop()
	bus.Close()

	// Đóng HTTP server với thời gian chờ tối đa 5 giây
	ctx, cancel := context.WithTimeout(context.Background(), 5*time.Second)
	defer cancel()

	if err := server.Shutdown(ctx); err != nil {
		log.Fatalf("Server forced to shutdown: %v", err)
	}

	logger.Info("interaction-service stopped gracefully")
}
