package messaging

import (
	"context"
	"fmt"

	"github.com/fhub/interaction-service/internal/core/ports"
)

// Ensure KafkaProducer implements ports.IEventProducer interface at compile time.
var _ ports.IEventProducer = (*KafkaProducer)(nil)

type KafkaProducer struct {
	// Configurations like broker addresses, client credentials, etc.
}

func NewKafkaProducer() *KafkaProducer {
	return &KafkaProducer{}
}

// PublishEvent publishes a message payload to a specific Kafka topic.
func (p *KafkaProducer) PublishEvent(ctx context.Context, topic string, payload interface{}) error {
	fmt.Printf("[KafkaProducer] Publishing event to topic '%s': %v\n", topic, payload)
	return nil
}
