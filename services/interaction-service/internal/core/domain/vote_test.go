package domain

import (
	"testing"
	"time"

	"github.com/stretchr/testify/assert"
)

func TestVoteCreationAndValidation(t *testing.T) {
	now := time.Now()
	vote := Vote{
		VoteID:      1,
		UserID:      10,
		ContentType: "Question",
		ContentID:   100,
		VoteType:    "Upvote",
		CreatedAt:   now,
	}

	assert.Equal(t, 1, vote.VoteID)
	assert.Equal(t, 10, vote.UserID)
	assert.Equal(t, "Question", vote.ContentType)
	assert.Equal(t, 100, vote.ContentID)
	assert.Equal(t, "Upvote", vote.VoteType)
	assert.Equal(t, "Vote", vote.TableName())
}
