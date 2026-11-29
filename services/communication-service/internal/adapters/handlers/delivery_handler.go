package handlers

import (
	"encoding/json"
	"net/http"
	"strconv"

	"github.com/fhub/communication-service/internal/core/ports"
)

// DeliveryHandler xử lý các HTTP request liên quan đến tiến trình phân phối thông báo.
type DeliveryHandler struct {
	service ports.IDeliveryService
}

// NewDeliveryHandler khởi tạo controller xử lý HTTP Requests cho Delivery
func NewDeliveryHandler(service ports.IDeliveryService) *DeliveryHandler {
	return &DeliveryHandler{service: service}
}

// ProcessDeliveries là endpoint gọi từ Admin (hoặc cron job từ ngoài) để kích hoạt quá trình quét và gửi thông báo.
func (h *DeliveryHandler) ProcessDeliveries(w http.ResponseWriter, r *http.Request) {
	// Mặc định batchSize là 100
	batchSize := 100

	// Lấy số lượng từ query params nếu có
	if bsStr := r.URL.Query().Get("batchSize"); bsStr != "" {
		if bs, err := strconv.Atoi(bsStr); err == nil && bs > 0 && bs <= 1000 {
			batchSize = bs
		}
	}

	// Gọi xuống Service để thực hiện Business Logic
	processed, err := h.service.ProcessPendingDeliveries(r.Context(), batchSize)
	if err != nil {
		http.Error(w, err.Error(), http.StatusInternalServerError)
		return
	}

	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(http.StatusOK)
	json.NewEncoder(w).Encode(map[string]interface{}{
		"message":   "Processing complete",
		"processed": processed,
	})
}
