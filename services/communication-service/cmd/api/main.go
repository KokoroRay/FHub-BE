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

	"github.com/fhub/communication-service/internal/adapters/handlers"
	"github.com/fhub/communication-service/internal/adapters/messaging"
	"github.com/fhub/communication-service/internal/adapters/repositories"
	ws "github.com/fhub/communication-service/internal/adapters/websocket"
	"github.com/fhub/communication-service/internal/config"
	"github.com/fhub/communication-service/internal/core/services"
	"github.com/fhub/communication-service/pkg/logger"
)

// main khởi tạo cấu hình, kết nối cơ sở dữ liệu, các thành phần nghiệp vụ và chạy HTTP server
func main() {
	logger.InitLogger()
	logger.Info("Starting communication-service...")

	cfg := config.LoadConfig()

	// Khởi tạo kết nối cơ sở dữ liệu bằng GORM và chạy AutoMigrate cho schema
	db, err := config.ConnectDatabase(cfg)
	if err != nil {
		logger.Warn(fmt.Sprintf("Warning: could not connect to PostgreSQL: %v. Server will continue...", err))
	} else {
		// Tự động đồng bộ cấu trúc bảng domain vào schema riêng của service
		if err := config.AutoMigrate(db); err != nil {
			logger.Warn(fmt.Sprintf("AutoMigrate warning for communication-service: %v", err))
		} else {
			logger.Info("Successfully auto-migrated schema tables for communication-service")
		}
	}
	_ = db

	// Khởi tạo các thành phần quản lý chiến dịch thông báo (Campaign)
	campaignRepo := repositories.NewCampaignRepository(db)
	campaignSvc := services.NewCampaignService(campaignRepo)
	campaignHandler := handlers.NewCampaignHandler(campaignSvc)

	// Khởi chạy Consumer đồng bộ tài khoản người dùng từ sự kiện định danh (Identity)
	workerCtx, workerCancel := context.WithCancel(context.Background())
	defer workerCancel()
	if err := messaging.StartIdentityConsumer(workerCtx, db); err != nil {
		logger.Fatal(fmt.Sprintf("Identity consumer startup failed: %v", err))
	}

	// Khởi tạo các thành phần quản lý phân phối thông báo (Delivery)
	deliveryRepo := repositories.NewDeliveryRepository(db)
	deliverySvc := services.NewDeliveryService(deliveryRepo)
	deliveryHandler := handlers.NewDeliveryHandler(deliverySvc)

	// Khởi tạo các thành phần quản lý thông báo của sinh viên (Notification)
	notificationRepo := repositories.NewNotificationRepository(db)
	notificationSvc := services.NewNotificationService(notificationRepo)
	notificationHandler := handlers.NewNotificationHandler(notificationSvc)

	// Khởi tạo các thành phần quản lý chặn người dùng (Block)
	blockRepo := repositories.NewBlockRepository(db)
	blockSvc := services.NewBlockService(blockRepo)
	blockHandler := handlers.NewBlockHandler(blockSvc)

	// Khởi tạo các thành phần quản lý hội thoại trực tiếp (Conversation)
	conversationRepo := repositories.NewConversationRepository(db)
	conversationSvc := services.NewConversationService(conversationRepo, blockRepo)
	conversationHandler := handlers.NewConversationHandler(conversationSvc)

	// Khởi tạo các thành phần quản lý tin nhắn (Message)
	messageRepo := repositories.NewMessageRepository(db)
	messageSvc := services.NewMessageService(messageRepo, conversationRepo, blockRepo)
	messageHandler := handlers.NewMessageHandler(messageSvc)

	// Khởi tạo các thành phần WebSocket thời gian thực
	hub := ws.GetGlobalHub()
	wsHandler := ws.NewHandler(hub)

	// Thiết lập router HTTP với đầy đủ các handler
	router := handlers.SetupRouter(
		campaignHandler,
		deliveryHandler,
		notificationHandler,
		blockHandler,
		conversationHandler,
		messageHandler,
		wsHandler,
	)

	// Cấu hình và khởi chạy HTTP server trên goroutine riêng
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

	// Lắng nghe tín hiệu hệ thống để dừng server an toàn (graceful shutdown)
	quit := make(chan os.Signal, 1)
	signal.Notify(quit, syscall.SIGINT, syscall.SIGTERM)
	<-quit
	logger.Info("Shutting down server...")

	ctx, cancel := context.WithTimeout(context.Background(), 5*time.Second)
	defer cancel()

	if err := server.Shutdown(ctx); err != nil {
		log.Fatalf("Server forced to shutdown: %v", err)
	}

	logger.Info("communication-service stopped gracefully")
}
