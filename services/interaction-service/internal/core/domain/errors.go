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
	ErrForbidden            = errors.New("forbidden action")

	// Reputation domain errors
	ErrRuleNotFound         = errors.New("reputation rule not found")
	ErrRuleInactive         = errors.New("reputation rule is inactive")
	ErrRuleAlreadyExists    = errors.New("reputation rule with this code already exists")
	ErrAccountDeactivated   = errors.New("engagement account is deactivated")
	ErrDailyLimitExceeded   = errors.New("reputation daily limit exceeded for this rule")
	ErrDuplicateEvent       = errors.New("reputation event already processed (duplicate event)")

	// Badge domain errors
	ErrBadgeNotFound        = errors.New("badge not found")
	ErrBadgeInactive        = errors.New("badge is inactive")
	ErrBadgeAlreadyExists   = errors.New("achievement badge with this code already exists")
	ErrBadgeInUse           = errors.New("cannot delete achievement badge rule that has already been awarded to users; deactivate it instead")
	ErrBadgeAlreadyAwarded  = errors.New("badge has already been awarded to this user")
	ErrBadgeNotAwarded      = errors.New("badge has not been awarded or is already revoked")
)
