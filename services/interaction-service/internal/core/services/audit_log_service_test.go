package services_test

import (
	"context"
	"errors"
	"strings"
	"testing"
	"time"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/fhub/interaction-service/internal/core/ports"
	"github.com/fhub/interaction-service/internal/core/services"
	"github.com/stretchr/testify/assert"
	"github.com/stretchr/testify/mock"
)

// MockAuditLogRepository is a testify mock for the AuditLogRepository port
type MockAuditLogRepository struct {
	mock.Mock
}

func (m *MockAuditLogRepository) FindLogs(ctx context.Context, filter ports.AuditLogFilter) (ports.PaginatedAuditLogs, error) {
	args := m.Called(ctx, filter)
	return args.Get(0).(ports.PaginatedAuditLogs), args.Error(1)
}

func (m *MockAuditLogRepository) FindLogByID(ctx context.Context, id uint) (*domain.AuditLog, error) {
	args := m.Called(ctx, id)
	if args.Get(0) == nil {
		return nil, args.Error(1)
	}
	return args.Get(0).(*domain.AuditLog), args.Error(1)
}

func (m *MockAuditLogRepository) FindLogsForExport(ctx context.Context, filter ports.AuditLogFilter) ([]domain.AuditLog, error) {
	args := m.Called(ctx, filter)
	return args.Get(0).([]domain.AuditLog), args.Error(1)
}

// ============================================================
// Test: GetAuditLogs
// ============================================================

func TestGetAuditLogs_Success(t *testing.T) {
	mockRepo := new(MockAuditLogRepository)
	service := services.NewAuditLogService(mockRepo)

	filter := ports.AuditLogFilter{Page: 1, PageSize: 10}
	expected := ports.PaginatedAuditLogs{
		Logs:       []domain.AuditLog{{ID: 1, ActionType: "CREATE"}},
		Total:      1,
		Page:       1,
		PageSize:   10,
		TotalPages: 1,
	}

	mockRepo.On("FindLogs", mock.Anything, filter).Return(expected, nil)

	result, err := service.GetAuditLogs(context.Background(), filter)

	assert.NoError(t, err)
	assert.Equal(t, int64(1), result.Total)
	assert.Len(t, result.Logs, 1)
}

func TestGetAuditLogs_DBError(t *testing.T) {
	mockRepo := new(MockAuditLogRepository)
	service := services.NewAuditLogService(mockRepo)

	filter := ports.AuditLogFilter{}
	mockRepo.On("FindLogs", mock.Anything, filter).Return(ports.PaginatedAuditLogs{}, errors.New("connection refused"))

	_, err := service.GetAuditLogs(context.Background(), filter)

	assert.Error(t, err)
	assert.Equal(t, "connection refused", err.Error())
}

// ============================================================
// Test: GetLogDetail
// ============================================================

func TestGetLogDetail_Found(t *testing.T) {
	mockRepo := new(MockAuditLogRepository)
	service := services.NewAuditLogService(mockRepo)

	expectedLog := &domain.AuditLog{ID: 1, ActionType: "DELETE", Status: "Success"}
	mockRepo.On("FindLogByID", mock.Anything, uint(1)).Return(expectedLog, nil)

	log, err := service.GetLogDetail(context.Background(), 1)

	assert.NoError(t, err)
	assert.NotNil(t, log)
	assert.Equal(t, uint(1), log.ID)
	assert.Equal(t, "DELETE", log.ActionType)
}

func TestGetLogDetail_NotFound(t *testing.T) {
	mockRepo := new(MockAuditLogRepository)
	service := services.NewAuditLogService(mockRepo)

	// Repository returns nil, nil to signal "not found" (pattern for not raising a DB error)
	mockRepo.On("FindLogByID", mock.Anything, uint(99)).Return(nil, nil)

	log, err := service.GetLogDetail(context.Background(), 99)

	assert.Nil(t, log)
	assert.Error(t, err)
	assert.True(t, errors.Is(err, domain.ErrAuditLogNotFound))
}

func TestGetLogDetail_DBError(t *testing.T) {
	mockRepo := new(MockAuditLogRepository)
	service := services.NewAuditLogService(mockRepo)

	mockRepo.On("FindLogByID", mock.Anything, uint(1)).Return(nil, errors.New("timeout"))

	log, err := service.GetLogDetail(context.Background(), 1)

	assert.Nil(t, log)
	assert.Error(t, err)
	assert.Equal(t, "timeout", err.Error())
}

// ============================================================
// Test: ExportLogs
// ============================================================

func TestExportLogs_Success(t *testing.T) {
	mockRepo := new(MockAuditLogRepository)
	service := services.NewAuditLogService(mockRepo)

	logs := []domain.AuditLog{
		{ID: 1, ActorID: 123, ActionType: "DELETE", ResourceName: "User", Status: "Success", Timestamp: time.Now()},
	}
	filter := ports.AuditLogFilter{ActionType: "DELETE"}
	mockRepo.On("FindLogsForExport", mock.Anything, filter).Return(logs, nil)

	csvData, err := service.ExportLogs(context.Background(), filter)

	assert.NoError(t, err)
	assert.NotNil(t, csvData)
	content := string(csvData)
	assert.True(t, strings.Contains(content, "LogID,ActorID,ActionType,ResourceName,TargetID,Timestamp,Status,Details"))
	assert.True(t, strings.Contains(content, "DELETE"))
}

func TestExportLogs_DBError(t *testing.T) {
	mockRepo := new(MockAuditLogRepository)
	service := services.NewAuditLogService(mockRepo)

	filter := ports.AuditLogFilter{}
	mockRepo.On("FindLogsForExport", mock.Anything, filter).Return([]domain.AuditLog{}, errors.New("DB error"))

	csvData, err := service.ExportLogs(context.Background(), filter)

	assert.Error(t, err)
	assert.Nil(t, csvData)
}

// ============================================================
// Test: ExportGlobalReport
// ============================================================

func TestExportGlobalReport_Success(t *testing.T) {
	mockRepo := new(MockAuditLogRepository)
	service := services.NewAuditLogService(mockRepo)

	logs := []domain.AuditLog{
		{ID: 10, ActorID: 1, ActionType: "UPDATE", ResourceName: "Campus", Status: "Success", Timestamp: time.Now()},
	}
	filter := ports.AuditLogFilter{StartDate: "2026-01-01", EndDate: "2026-12-31"}
	mockRepo.On("FindLogsForExport", mock.Anything, filter).Return(logs, nil)

	csvData, err := service.ExportGlobalReport(context.Background(), "2026-01-01", "2026-12-31")

	assert.NoError(t, err)
	assert.NotNil(t, csvData)
	assert.True(t, strings.Contains(string(csvData), "UPDATE"))
}

func TestExportGlobalReport_DBError(t *testing.T) {
	mockRepo := new(MockAuditLogRepository)
	service := services.NewAuditLogService(mockRepo)

	filter := ports.AuditLogFilter{StartDate: "2026-01-01", EndDate: "2026-12-31"}
	mockRepo.On("FindLogsForExport", mock.Anything, filter).Return([]domain.AuditLog{}, errors.New("DB error"))

	csvData, err := service.ExportGlobalReport(context.Background(), "2026-01-01", "2026-12-31")

	assert.Error(t, err)
	assert.Equal(t, "DB error", err.Error())
	assert.Nil(t, csvData)
}
