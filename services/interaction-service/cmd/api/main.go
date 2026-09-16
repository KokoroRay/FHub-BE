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
	var badgeHandler *handlers.BadgeHandler
	if db != nil {
		badgeRepo := repositories.NewBadgeRepository(db)
		badgeService := services.NewBadgeService(badgeRepo)
		badgeHandler = handlers.NewBadgeHandler(badgeService)
	}

	router := handlers.SetupRouter(badgeHandler)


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

	logger.Info("interaction-service stopped gracefully")
}
