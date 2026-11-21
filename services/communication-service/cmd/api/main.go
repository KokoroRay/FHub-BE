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

func main() {
	logger.InitLogger()
	logger.Info("Starting communication-service...")

	cfg := config.LoadConfig()

	// Initialize database with GORM
	db, err := config.ConnectDatabase(cfg)
	if err != nil {
		logger.Warn(fmt.Sprintf("Warning: could not connect to PostgreSQL: %v. Server will continue...", err))
	} else {
		// Auto-migrate domain entities into the dedicated schema
		if err := config.AutoMigrate(db); err != nil {
			logger.Warn(fmt.Sprintf("AutoMigrate warning for communication-service: %v", err))
		} else {
			logger.Info("Successfully auto-migrated schema tables for communication-service")
		}
	}
	_ = db

	// Initialize Campaign components
	campaignRepo := repositories.NewCampaignRepository(db)
	campaignSvc := services.NewCampaignService(campaignRepo)
	campaignHandler := handlers.NewCampaignHandler(campaignSvc)

	workerCtx, workerCancel := context.WithCancel(context.Background())
	defer workerCancel()
	if err := messaging.StartIdentityConsumer(workerCtx, db); err != nil {
		logger.Fatal(fmt.Sprintf("Identity consumer startup failed: %v", err))
	}

	// Initialize Delivery components
	deliveryRepo := repositories.NewDeliveryRepository(db)
	deliverySvc := services.NewDeliveryService(deliveryRepo)
	deliveryHandler := handlers.NewDeliveryHandler(deliverySvc)

	// Initialize Notification components (Student – Notification Management)
	notificationRepo := repositories.NewNotificationRepository(db)
	notificationSvc := services.NewNotificationService(notificationRepo)
	notificationHandler := handlers.NewNotificationHandler(notificationSvc)

	// Initialize Block components (Student – User Blocking Management - WBS 10.7, 10.8, 10.9)
	blockRepo := repositories.NewBlockRepository(db)
	blockSvc := services.NewBlockService(blockRepo)
	blockHandler := handlers.NewBlockHandler(blockSvc)

	// Initialize Conversation components (Student – Conversation Management - WBS 10.1, 10.2, 10.3)
	conversationRepo := repositories.NewConversationRepository(db)
	conversationSvc := services.NewConversationService(conversationRepo, blockRepo)
	conversationHandler := handlers.NewConversationHandler(conversationSvc)

	// Initialize Message components (Student – Message Management - WBS 10.4, 10.5, 10.6)
	messageRepo := repositories.NewMessageRepository(db)
	messageSvc := services.NewMessageService(messageRepo, conversationRepo, blockRepo)
	messageHandler := handlers.NewMessageHandler(messageSvc)

	// Initialize WebSocket Real-time components
	hub := ws.GetGlobalHub()
	wsHandler := ws.NewHandler(hub)

	router := handlers.SetupRouter(
		campaignHandler,
		deliveryHandler,
		notificationHandler,
		blockHandler,
		conversationHandler,
		messageHandler,
		wsHandler,
	)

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
	logger.Info("Shutting down server...")

	ctx, cancel := context.WithTimeout(context.Background(), 5*time.Second)
	defer cancel()

	if err := server.Shutdown(ctx); err != nil {
		log.Fatalf("Server forced to shutdown: %v", err)
	}

	logger.Info("communication-service stopped gracefully")
}
