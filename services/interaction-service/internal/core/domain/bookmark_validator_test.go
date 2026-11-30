package domain_test

import (
	"strings"
	"testing"

	"github.com/fhub/interaction-service/internal/core/domain"
	"github.com/stretchr/testify/assert"
	"github.com/stretchr/testify/require"
)

func TestBookmarkValidator_AllBranches(t *testing.T) {
	assert.NoError(t, domain.ValidateUserId(1))
	assert.ErrorIs(t, domain.ValidateUserId(0), domain.ErrInvalidInput)

	assert.NoError(t, domain.ValidateBookmarkId(10))
	assert.ErrorIs(t, domain.ValidateBookmarkId(-1), domain.ErrInvalidInput)

	assert.NoError(t, domain.ValidateExternalTargetId(5))
	assert.ErrorIs(t, domain.ValidateExternalTargetId(0), domain.ErrInvalidInput)

	// NormalizeTargetType
	typ, err := domain.NormalizeTargetType("  study_material ")
	require.NoError(t, err)
	assert.Equal(t, "StudyMaterial", typ)

	_, err = domain.NormalizeTargetType("   ")
	assert.ErrorIs(t, err, domain.ErrInvalidInput)

	_, err = domain.NormalizeTargetType(strings.Repeat("A", 51))
	assert.ErrorIs(t, err, domain.ErrInvalidInput)

	_, err = domain.NormalizeTargetType("Article!")
	assert.ErrorIs(t, err, domain.ErrInvalidInput)

	_, err = domain.NormalizeTargetType("UnknownType")
	assert.ErrorIs(t, err, domain.ErrInvalidInput)

	// ValidateAndSanitizeNote
	n, err := domain.ValidateAndSanitizeNote("   ")
	require.NoError(t, err)
	assert.Nil(t, n)

	n, err = domain.ValidateAndSanitizeNote("  Good   note\nline2  ")
	require.NoError(t, err)
	require.NotNil(t, n)
	assert.Equal(t, "Good note\nline2", *n)

	_, err = domain.ValidateAndSanitizeNote(strings.Repeat("a", 501))
	assert.ErrorIs(t, err, domain.ErrInvalidInput)

	_, err = domain.ValidateAndSanitizeNote("bad\x00char")
	assert.ErrorIs(t, err, domain.ErrInvalidInput)

	_, err = domain.ValidateAndSanitizeNote("<b>bold</b>")
	assert.ErrorIs(t, err, domain.ErrInvalidInput)

	_, err = domain.ValidateAndSanitizeNote("javascript:alert(1)")
	assert.ErrorIs(t, err, domain.ErrInvalidInput)

	_, err = domain.ValidateAndSanitizeNote("DROP TABLE users")
	assert.ErrorIs(t, err, domain.ErrInvalidInput)

	// ValidateAddBookmarkRequest
	_, err = domain.ValidateAddBookmarkRequest(nil)
	assert.ErrorIs(t, err, domain.ErrInvalidInput)

	req := &domain.AddBookmarkRequest{TargetType: "bad", ExternalTargetId: 1}
	_, err = domain.ValidateAddBookmarkRequest(req)
	assert.ErrorIs(t, err, domain.ErrInvalidInput)

	req = &domain.AddBookmarkRequest{TargetType: "Article", ExternalTargetId: 0}
	_, err = domain.ValidateAddBookmarkRequest(req)
	assert.ErrorIs(t, err, domain.ErrInvalidInput)

	req = &domain.AddBookmarkRequest{TargetType: "Article", ExternalTargetId: 5, Note: "<b>bad</b>"}
	_, err = domain.ValidateAddBookmarkRequest(req)
	assert.ErrorIs(t, err, domain.ErrInvalidInput)

	req = &domain.AddBookmarkRequest{TargetType: "question", ExternalTargetId: 5, Note: "  save   for  exam "}
	notePtr, err := domain.ValidateAddBookmarkRequest(req)
	require.NoError(t, err)
	assert.Equal(t, "Question", req.TargetType)
	assert.Equal(t, "save for exam", req.Note)
	require.NotNil(t, notePtr)

	req = &domain.AddBookmarkRequest{TargetType: "workflow", ExternalTargetId: 6, Note: "   "}
	notePtr, err = domain.ValidateAddBookmarkRequest(req)
	require.NoError(t, err)
	assert.Nil(t, notePtr)
	assert.Equal(t, "", req.Note)
}
