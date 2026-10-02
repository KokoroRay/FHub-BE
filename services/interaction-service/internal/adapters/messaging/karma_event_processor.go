package messaging

import (
	"context"
	"fmt"
	"sync"

	"github.com/fhub/interaction-service/internal/core/ports"
	"github.com/fhub/interaction-service/pkg/logger"
)

// KarmaEventProcessor represents the 19.7 [SYSTEM] background worker
type KarmaEventProcessor struct {
	bus               ports.IEventBus
	reputationService ports.IReputationService
	workerCount       int
	stopChan          chan struct{}
	wg                sync.WaitGroup
}

func NewKarmaEventProcessor(
	bus ports.IEventBus,
	reputationService ports.IReputationService,
	workerCount int,
) *KarmaEventProcessor {
	if workerCount <= 0 {
		workerCount = 3
	}
	return &KarmaEventProcessor{
		bus:               bus,
		reputationService: reputationService,
		workerCount:       workerCount,
		stopChan:          make(chan struct{}),
	}
}

func (p *KarmaEventProcessor) Start(ctx context.Context) {
	eventChan := p.bus.SubscribeReputationEvents()
	logger.Info(fmt.Sprintf("Starting Karma Calculation & Event Processor [SYSTEM] with %d workers", p.workerCount))

	for i := 1; i <= p.workerCount; i++ {
		p.wg.Add(1)
		go func(workerId int) {
			defer p.wg.Done()
			for {
				select {
				case <-ctx.Done():
					return
				case <-p.stopChan:
					return
				case event, ok := <-eventChan:
					if !ok {
						return
					}
					// Process the incoming reputation event
					resp, err := p.reputationService.ProcessEvent(ctx, event)
					if err != nil {
						logger.Warn(fmt.Sprintf("[Worker-%d] Failed to process reputation event for User %d, Rule %s: %v",
							workerId, event.UserId, event.RuleCode, err))
					} else {
						logger.Info(fmt.Sprintf("[Worker-%d] Successfully processed reputation event: User %d awarded %d karma (New score: %d)",
							workerId, resp.UserId, resp.PointsDelta, resp.NewReputation))
					}
				}
			}
		}(i)
	}
}

func (p *KarmaEventProcessor) Stop() {
	close(p.stopChan)
	p.wg.Wait()
	logger.Info("Karma Calculation & Event Processor [SYSTEM] stopped gracefully")
}
