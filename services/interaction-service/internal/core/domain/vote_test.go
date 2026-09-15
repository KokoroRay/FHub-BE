package domain

import (
	"testing"
	"time"

	"github.com/stretchr/testify/assert"
)

func TestVoteCreationAndValidation(t *testing.T) {
	now := time.Now()
	vote := Vote{
		VoteID:       1,
		TargetItemID: 100,
		UserID:       10,
		VoteValue:    1,
		CreatedAt:    now,
	}

	assert.Equal(t, 1, vote.VoteID)
	assert.Equal(t, 100, vote.TargetItemID)
	assert.Equal(t, 10, vote.UserID)
	assert.Equal(t, int16(1), vote.VoteValue)
	assert.Equal(t, "interaction_vote", vote.TableName())
}
