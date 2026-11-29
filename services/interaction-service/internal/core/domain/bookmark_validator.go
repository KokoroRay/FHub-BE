package domain

import (
	"fmt"
	"regexp"
	"strings"
	"unicode"
	"unicode/utf8"
)

// AllowedTargetTypes định nghĩa danh sách trắng các loại đối tượng hợp lệ trong hệ thống
var AllowedTargetTypes = map[string]string{
	"ARTICLE":       "Article",
	"QUESTION":      "Question",
	"ANSWER":        "Answer",
	"COURSEREVIEW":  "CourseReview",
	"STUDYMATERIAL": "StudyMaterial",
	"STUDY_MATERIAL": "StudyMaterial",
	"MATERIAL": "StudyMaterial",
	"WORKFLOW": "Workflow",
	"SERIES":        "Series",
}

// Các biểu thức chính quy phục vụ kiểm tra an toàn đầu vào
var (
	htmlTagRegex    = regexp.MustCompile(`(?i)<[^>]+>`)
	scriptXssRegex  = regexp.MustCompile(`(?i)(<script|javascript:|onerror\s*=|onload\s*=|eval\s*\(|alert\s*\(|<iframe|<svg|<img|<body|<embed|<object)`)
	sqlInjectRegex  = regexp.MustCompile(`(?i)(\bDROP\s+TABLE\b|\bUNION\s+SELECT\b|\bALTER\s+TABLE\b|\bDELETE\s+FROM\b|\bINSERT\s+INTO\b|--|/\*|\*/|\bOR\b\s+['"]?\d+['"]?\s*=\s*['"]?\d+|\bAND\b\s+['"]?\d+['"]?\s*=\s*['"]?\d+)`)
	multiSpaceRegex = regexp.MustCompile(`[^\S\r\n]{2,}`)
)

// ValidateUserId kiểm tra ID người dùng phải là số nguyên dương
func ValidateUserId(userId int64) error {
	if userId <= 0 {
		return fmt.Errorf("%w: user_id must be a positive integer greater than 0", ErrInvalidInput)
	}
	return nil
}

// ValidateBookmarkId kiểm tra ID bookmark phải là số nguyên dương
func ValidateBookmarkId(bookmarkId int64) error {
	if bookmarkId <= 0 {
		return fmt.Errorf("%w: bookmark_id must be a positive integer greater than 0", ErrInvalidInput)
	}
	return nil
}

// ValidateExternalTargetId kiểm tra ID đối tượng bên ngoài phải là số nguyên dương
func ValidateExternalTargetId(id int64) error {
	if id <= 0 {
		return fmt.Errorf("%w: external_target_id must be a positive integer greater than 0", ErrInvalidInput)
	}
	return nil
}

// NormalizeTargetType kiểm tra tính hợp lệ và chuẩn hóa loại đối tượng theo danh sách trắng
func NormalizeTargetType(targetType string) (string, error) {
	trimmed := strings.TrimSpace(targetType)
	if trimmed == "" {
		return "", fmt.Errorf("%w: target_type cannot be null, empty, or whitespace", ErrInvalidInput)
	}

	if len(trimmed) > 50 {
		return "", fmt.Errorf("%w: target_type exceeds maximum length of 50 characters", ErrInvalidInput)
	}

	// Kiểm tra an toàn: chỉ cho phép ký tự chữ, số và dấu gạch dưới
	for _, r := range trimmed {
		if !unicode.IsLetter(r) && !unicode.IsDigit(r) && r != '_' {
			return "", fmt.Errorf("%w: target_type contains forbidden characters: %q", ErrInvalidInput, r)
		}
	}

	// Đối chiếu với danh sách các loại đối tượng được phép
	lookupKey := strings.ToUpper(strings.ReplaceAll(trimmed, "_", ""))
	canonical, ok := AllowedTargetTypes[lookupKey]
	if !ok {
		return "", fmt.Errorf("%w: target_type %q is invalid. Must be one of: Article, Question, Answer, CourseReview, StudyMaterial, Series", ErrInvalidInput, trimmed)
	}

	return canonical, nil
}

// ValidateAndSanitizeNote kiểm tra hợp lệ, lọc mã độc và chuẩn hóa ghi chú bookmark
func ValidateAndSanitizeNote(note string) (*string, error) {
	trimmed := strings.TrimSpace(note)
	if trimmed == "" {
		return nil, nil
	}

	// Kiểm tra độ dài tối đa 500 ký tự
	runeCount := utf8.RuneCountInString(trimmed)
	if runeCount > 500 {
		return nil, fmt.Errorf("%w: note cannot exceed 500 characters (got %d)", ErrInvalidInput, runeCount)
	}

	// Kiểm tra ký tự điều khiển không in được
	for _, r := range trimmed {
		if unicode.IsControl(r) && r != '\n' && r != '\r' && r != '\t' {
			return nil, fmt.Errorf("%w: note contains unprintable control characters", ErrInvalidInput)
		}
	}

	// Kiểm tra thẻ HTML/XML không được phép
	if htmlTagRegex.MatchString(trimmed) {
		return nil, fmt.Errorf("%w: note contains forbidden HTML or XML tags", ErrInvalidInput)
	}

	// Kiểm tra mẫu script hoặc XSS
	if scriptXssRegex.MatchString(trimmed) {
		return nil, fmt.Errorf("%w: note contains unsafe script or XSS patterns", ErrInvalidInput)
	}

	// Kiểm tra từ khóa SQL Injection
	if sqlInjectRegex.MatchString(trimmed) {
		return nil, fmt.Errorf("%w: note contains unsafe SQL keywords", ErrInvalidInput)
	}

	// Chuẩn hóa nhiều khoảng trắng ngang liên tiếp thành một khoảng trắng
	sanitized := multiSpaceRegex.ReplaceAllString(trimmed, " ")

	return &sanitized, nil
}

// ValidateAddBookmarkRequest kiểm tra và chuẩn hóa toàn bộ trường trong AddBookmarkRequest
func ValidateAddBookmarkRequest(req *AddBookmarkRequest) (*string, error) {
	if req == nil {
		return nil, fmt.Errorf("%w: request body cannot be null", ErrInvalidInput)
	}

	canonicalType, err := NormalizeTargetType(req.TargetType)
	if err != nil {
		return nil, err
	}
	req.TargetType = canonicalType

	if err := ValidateExternalTargetId(req.ExternalTargetId); err != nil {
		return nil, err
	}

	sanitizedNote, err := ValidateAndSanitizeNote(req.Note)
	if err != nil {
		return nil, err
	}

	if sanitizedNote != nil {
		req.Note = *sanitizedNote
	} else {
		req.Note = ""
	}

	return sanitizedNote, nil
}

