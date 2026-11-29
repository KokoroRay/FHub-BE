package messaging

import (
	"context"
	"fmt"
	"sync"

	"github.com/fhub/interaction-service/internal/core/ports"
	"github.com/fhub/interaction-service/pkg/logger"
)

// BadgeEvaluatorWorker là Worker nền tự động lắng nghe Event Bus và đánh giá trao Badge cho người dùng
type BadgeEvaluatorWorker struct {
	bus          ports.IEventBus
	badgeService ports.IBadgeService
	workerCount  int
	stopChan     chan struct{}
	wg           sync.WaitGroup
}

// NewBadgeEvaluatorWorker khởi tạo BadgeEvaluatorWorker với số lượng goroutine worker chỉ định
func NewBadgeEvaluatorWorker(
	bus ports.IEventBus,
	badgeService ports.IBadgeService,
	workerCount int,
) *BadgeEvaluatorWorker {
	if workerCount <= 0 {
		workerCount = 2
	}
	return &BadgeEvaluatorWorker{
		bus:          bus,
		badgeService: badgeService,
		workerCount:  workerCount,
		stopChan:     make(chan struct{}),
	}
}

// Start khởi chạy pool goroutine lắng nghe kênh đánh giá Badge từ Event Bus
func (w *BadgeEvaluatorWorker) Start(ctx context.Context) {
	evalChan := w.bus.SubscribeBadgeEvaluations()
	logger.Info(fmt.Sprintf("Starting Automated Badge Evaluator [SYSTEM] with %d workers", w.workerCount))

	// Khởi tạo các worker xử lý song song yêu cầu đánh giá Badge
	for i := 1; i <= w.workerCount; i++ {
		w.wg.Add(1)
		go func(workerId int) {
			defer w.wg.Done()
			for {
				select {
				case <-ctx.Done():
					return
				case <-w.stopChan:
					return
				case userId, ok := <-evalChan:
					if !ok {
						return
					}
					// Thực hiện đánh giá tiêu chí và tự động trao Badge mới nếu đạt chuẩn
					res, err := w.badgeService.EvaluateAndAward(ctx, userId)
					if err != nil {
						logger.Warn(fmt.Sprintf("[BadgeWorker-%d] Failed to evaluate badges for User %d: %v",
							workerId, userId, err))
					} else if len(res.NewBadgesAwarded) > 0 {
						for _, b := range res.NewBadgesAwarded {
							logger.Info(fmt.Sprintf("[BadgeWorker-%d] 🎉 User %d unlocked Badge '%s' (%s)!",
								workerId, userId, b.BadgeName, b.BadgeCode))
						}
					}
				}
			}
		}(i)
	}
}

// Stop gửi tín hiệu dừng và chờ toàn bộ worker đánh giá Badge kết thúc an toàn
func (w *BadgeEvaluatorWorker) Stop() {
	close(w.stopChan)
	w.wg.Wait()
	logger.Info("Automated Badge Evaluator [SYSTEM] stopped gracefully")
}
