package handlers

import (
	"encoding/json"
	"net/http"
)

func SetupRouter(campaignHandler *CampaignHandler, deliveryHandler *DeliveryHandler) *http.ServeMux {
	mux := http.NewServeMux()

	mux.HandleFunc("GET /health", func(w http.ResponseWriter, r *http.Request) {
		w.Header().Set("Content-Type", "application/json")
		w.WriteHeader(http.StatusOK)
		json.NewEncoder(w).Encode(map[string]string{
			"status":  "healthy",
			"service": "communication-service",
		})
	})

	if campaignHandler != nil {
		mux.HandleFunc("POST /api/communication/broadcasts", campaignHandler.CreateBroadcast)
		mux.HandleFunc("DELETE /api/communication/broadcasts/{id}", campaignHandler.DeleteBroadcast)
	}

	if deliveryHandler != nil {
		// Endpoint dành cho Admin kích hoạt luồng xử lý thông báo
		mux.HandleFunc("POST /api/communication/admin/deliveries/process", deliveryHandler.ProcessDeliveries)
	}

	return mux
}
