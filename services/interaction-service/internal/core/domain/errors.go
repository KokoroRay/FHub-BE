package domain

import (
	"errors"
)

var (
	ErrNotFound             = errors.New("resource not found")
	ErrDuplicateBookmark    = errors.New("bookmark already exists for this target")
	ErrInvalidInput         = errors.New("invalid input")
	ErrInternal             = errors.New("internal server error")
	ErrUnauthorized         = errors.New("unauthorized access")
)
