package domain

import (
	"fmt"
	"strings"
	"time"
)

// AllowedVoteTargetTypes is the whitelist of valid target types for votes.
var AllowedVoteTargetTypes = map[string]bool{
	"ARTICLE":        true,
	"WORKFLOW":       true,
	"QUESTION":       true,
	"ANSWER":         true,
	"COMMENT":        true,
	"STUDY_MATERIAL": true,
}

// ProcessVoteRequest is the payload for casting or changing a vote.
type ProcessVoteRequest struct {
	TargetType string `json:"target_type"` // e.g. "ARTICLE"
	TargetId   int64  `json:"target_id"`   // external content ID
	VoteValue  int16  `json:"vote_value"`  // +1 (upvote) or -1 (downvote)
}

// VoteResponse is the response returned after a vote operation.
type VoteResponse struct {
	VoteId      int64      `json:"vote_id"`
	TargetType  string     `json:"target_type"`
	TargetId    int64      `json:"target_id"`
	VoteValue   int16      `json:"vote_value"`
	RevokedAt   *time.Time `json:"revoked_at,omitempty"`
	CreatedAt   time.Time  `json:"created_at"`
	UpdatedAt   time.Time  `json:"updated_at"`
}

// VoteStatsResponse holds aggregated voting statistics for a single target.
type VoteStatsResponse struct {
	TargetType    string `json:"target_type"`
	TargetId      int64  `json:"target_id"`
	UpvoteCount   int64  `json:"upvote_count"`
	DownvoteCount int64  `json:"downvote_count"`
	NetScore      int64  `json:"net_score"`
	// MyVote is nil when the caller has not voted, or when the vote was revoked.
	MyVoteValue *int16 `json:"my_vote_value,omitempty"`
}

// NormalizeTargetType uppercases and validates a target type string.
func NormalizeVoteTargetType(raw string) (string, error) {
	t := strings.ToUpper(strings.TrimSpace(raw))
	if t == "MATERIAL" || t == "STUDYMATERIAL" {
		t = "STUDY_MATERIAL"
	}
	if !AllowedVoteTargetTypes[t] {
		return "", fmt.Errorf("%w: target_type must be one of ARTICLE, WORKFLOW, QUESTION, ANSWER, COMMENT, STUDY_MATERIAL", ErrInvalidInput)
	}
	return t, nil
}

// ValidateProcessVoteRequest validates a ProcessVoteRequest.
func ValidateProcessVoteRequest(req *ProcessVoteRequest) error {
	if req.TargetId <= 0 {
		return fmt.Errorf("%w: target_id must be a positive integer", ErrInvalidInput)
	}
	if req.VoteValue != 1 && req.VoteValue != -1 {
		return fmt.Errorf("%w: vote_value must be +1 (upvote) or -1 (downvote)", ErrInvalidInput)
	}
	if _, err := NormalizeVoteTargetType(req.TargetType); err != nil {
		return err
	}
	return nil
}
