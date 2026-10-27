package domain

import (
	"fmt"
	"regexp"
	"strings"
	"unicode"
	"unicode/utf8"
)

// AllowedTargetTypes defines the whitelist of valid target entities in the system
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

// Regex patterns for security checks
var (
	htmlTagRegex    = regexp.MustCompile(`(?i)<[^>]+>`)
	scriptXssRegex  = regexp.MustCompile(`(?i)(<script|javascript:|onerror\s*=|onload\s*=|eval\s*\(|alert\s*\(|<iframe|<svg|<img|<body|<embed|<object)`)
	sqlInjectRegex  = regexp.MustCompile(`(?i)(\bDROP\s+TABLE\b|\bUNION\s+SELECT\b|\bALTER\s+TABLE\b|\bDELETE\s+FROM\b|\bINSERT\s+INTO\b|--|/\*|\*/|\bOR\b\s+['"]?\d+['"]?\s*=\s*['"]?\d+|\bAND\b\s+['"]?\d+['"]?\s*=\s*['"]?\d+)`)
	multiSpaceRegex = regexp.MustCompile(`[^\S\r\n]{2,}`)
)

// ValidateUserId validates that the user ID is a valid positive integer
func ValidateUserId(userId int64) error {
	if userId <= 0 {
		return fmt.Errorf("%w: user_id must be a positive integer greater than 0", ErrInvalidInput)
	}
	return nil
}

// ValidateBookmarkId validates that the bookmark ID is a valid positive integer
func ValidateBookmarkId(bookmarkId int64) error {
	if bookmarkId <= 0 {
		return fmt.Errorf("%w: bookmark_id must be a positive integer greater than 0", ErrInvalidInput)
	}
	return nil
}

// ValidateExternalTargetId validates that the external target ID is a valid positive integer
func ValidateExternalTargetId(id int64) error {
	if id <= 0 {
		return fmt.Errorf("%w: external_target_id must be a positive integer greater than 0", ErrInvalidInput)
	}
	return nil
}

// NormalizeTargetType validates and normalizes the target type against the allowed enum whitelist
func NormalizeTargetType(targetType string) (string, error) {
	trimmed := strings.TrimSpace(targetType)
	if trimmed == "" {
		return "", fmt.Errorf("%w: target_type cannot be null, empty, or whitespace", ErrInvalidInput)
	}

	if len(trimmed) > 50 {
		return "", fmt.Errorf("%w: target_type exceeds maximum length of 50 characters", ErrInvalidInput)
	}

	// Security check: Target type must only contain alphanumeric characters
	for _, r := range trimmed {
		if !unicode.IsLetter(r) && !unicode.IsDigit(r) && r != '_' {
			return "", fmt.Errorf("%w: target_type contains forbidden characters: %q", ErrInvalidInput, r)
		}
	}

	// Target type should match one of the allowed target types
	lookupKey := strings.ToUpper(strings.ReplaceAll(trimmed, "_", ""))
	canonical, ok := AllowedTargetTypes[lookupKey]
	if !ok {
		return "", fmt.Errorf("%w: target_type %q is invalid. Must be one of: Article, Question, Answer, CourseReview, StudyMaterial, Series", ErrInvalidInput, trimmed)
	}

	return canonical, nil
}

// ValidateAndSanitizeNote validates and sanitizes the optional bookmark note
func ValidateAndSanitizeNote(note string) (*string, error) {
	trimmed := strings.TrimSpace(note)
	if trimmed == "" {
		return nil, nil
	}

	// Check max length (500 runes)
	runeCount := utf8.RuneCountInString(trimmed)
	if runeCount > 500 {
		return nil, fmt.Errorf("%w: note cannot exceed 500 characters (got %d)", ErrInvalidInput, runeCount)
	}

	// Check for unprintable control characters
	for _, r := range trimmed {
		if unicode.IsControl(r) && r != '\n' && r != '\r' && r != '\t' {
			return nil, fmt.Errorf("%w: note contains unprintable control characters", ErrInvalidInput)
		}
	}

	// Security: Check for HTML / XML tags
	if htmlTagRegex.MatchString(trimmed) {
		return nil, fmt.Errorf("%w: note contains forbidden HTML or XML tags", ErrInvalidInput)
	}

	// Security: Check for XSS and script injection patterns
	if scriptXssRegex.MatchString(trimmed) {
		return nil, fmt.Errorf("%w: note contains unsafe script or XSS patterns", ErrInvalidInput)
	}

	// Security: Check for SQL Injection keywords
	if sqlInjectRegex.MatchString(trimmed) {
		return nil, fmt.Errorf("%w: note contains unsafe SQL keywords", ErrInvalidInput)
	}

	// Normalize multiple consecutive horizontal whitespaces to a single space
	sanitized := multiSpaceRegex.ReplaceAllString(trimmed, " ")

	return &sanitized, nil
}

// ValidateAddBookmarkRequest validates and sanitizes all fields in AddBookmarkRequest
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

