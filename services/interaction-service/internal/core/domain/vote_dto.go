package domain

import (
	"fmt"
	"strings"
	"time"
)

// AllowedVoteTargetTypes định nghĩa danh sách trắng các loại đối tượng hỗ trợ vote
var AllowedVoteTargetTypes = map[string]bool{
	"ARTICLE":        true,
	"WORKFLOW":       true,
	"QUESTION":       true,
	"ANSWER":         true,
	"COMMENT":        true,
	"STUDY_MATERIAL": true,
}

// ProcessVoteRequest là DTO yêu cầu tạo mới hoặc thay đổi vote
type ProcessVoteRequest struct {
	TargetType  string `json:"target_type"`             // Ví dụ: "ARTICLE"
	TargetId    int64  `json:"target_id"`               // ID nội dung bên ngoài
	VoteValue   int16  `json:"vote_value"`              // +1 (upvote) hoặc -1 (downvote)
	OwnerUserId *int64 `json:"owner_user_id,omitempty"` // ID tác giả nội dung (tùy chọn, dùng kiểm tra chống tự vote BR-40/BR-79)
}

// VoteResponse là DTO trả về kết quả sau khi xử lý thao tác vote
type VoteResponse struct {
	VoteId      int64      `json:"vote_id"`
	TargetType  string     `json:"target_type"`
	TargetId    int64      `json:"target_id"`
	VoteValue   int16      `json:"vote_value"`
	RevokedAt   *time.Time `json:"revoked_at,omitempty"`
	CreatedAt   time.Time  `json:"created_at"`
	UpdatedAt   time.Time  `json:"updated_at"`
}

// VoteStatsResponse là DTO chứa thống kê lượt vote tổng hợp của một đối tượng
type VoteStatsResponse struct {
	TargetType    string `json:"target_type"`
	TargetId      int64  `json:"target_id"`
	UpvoteCount   int64  `json:"upvote_count"`
	DownvoteCount int64  `json:"downvote_count"`
	NetScore      int64  `json:"net_score"`
	// MyVoteValue bằng nil khi người gọi chưa vote hoặc đã hủy vote
	MyVoteValue *int16 `json:"my_vote_value,omitempty"`
}

// NormalizeVoteTargetType chuyển chữ hoa và kiểm tra tính hợp lệ của loại đối tượng vote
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

// ValidateProcessVoteRequest kiểm tra tính hợp lệ của dữ liệu yêu cầu vote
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
