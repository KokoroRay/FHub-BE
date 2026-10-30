package auth_test

import (
	"crypto/hmac"
	"crypto/sha256"
	"encoding/base64"
	"encoding/json"
	"net/http"
	"net/http/httptest"
	"testing"
	"time"

	"github.com/fhub/communication-service/pkg/auth"
)

func createTestToken(claims auth.JWTClaims, secret string) string {
	header := map[string]string{"alg": "HS256", "typ": "JWT"}
	headerBytes, _ := json.Marshal(header)
	headerB64 := base64.RawURLEncoding.EncodeToString(headerBytes)

	payloadBytes, _ := json.Marshal(claims)
	payloadB64 := base64.RawURLEncoding.EncodeToString(payloadBytes)

	content := headerB64 + "." + payloadB64
	mac := hmac.New(sha256.New, []byte(secret))
	mac.Write([]byte(content))
	sig := mac.Sum(nil)
	sigB64 := base64.RawURLEncoding.EncodeToString(sig)

	return content + "." + sigB64
}

func TestVerifyToken(t *testing.T) {
	secret := auth.GetSecretKey()

	t.Run("Valid token", func(t *testing.T) {
		token := createTestToken(auth.JWTClaims{
			Subject: "42",
			Role:    "Student",
			Exp:     time.Now().Add(time.Hour).Unix(),
			Issuer:  "FHub",
		}, secret)

		claims, err := auth.VerifyToken(token, secret)
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if claims.Subject != "42" {
			t.Errorf("expected subject '42', got '%s'", claims.Subject)
		}
		if claims.Role != "Student" {
			t.Errorf("expected role 'Student', got '%s'", claims.Role)
		}
	})

	t.Run("Expired token", func(t *testing.T) {
		token := createTestToken(auth.JWTClaims{
			Subject: "42",
			Role:    "Student",
			Exp:     time.Now().Add(-time.Hour).Unix(),
			Issuer:  "FHub",
		}, secret)

		_, err := auth.VerifyToken(token, secret)
		if err != auth.ErrTokenExpired {
			t.Errorf("expected ErrTokenExpired, got %v", err)
		}
	})

	t.Run("Invalid signature", func(t *testing.T) {
		token := createTestToken(auth.JWTClaims{
			Subject: "42",
			Role:    "Student",
			Exp:     time.Now().Add(time.Hour).Unix(),
		}, "wrong_secret_key_12345678901234567890")

		_, err := auth.VerifyToken(token, secret)
		if err != auth.ErrInvalidToken {
			t.Errorf("expected ErrInvalidToken, got %v", err)
		}
	})

	t.Run("Malformed token", func(t *testing.T) {
		_, err := auth.VerifyToken("invalid.token", secret)
		if err != auth.ErrInvalidToken {
			t.Errorf("expected ErrInvalidToken, got %v", err)
		}
	})
}

func TestExtractUserIdFromRequest(t *testing.T) {
	secret := auth.GetSecretKey()

	t.Run("Bearer token present", func(t *testing.T) {
		token := createTestToken(auth.JWTClaims{
			Subject: "100",
			Exp:     time.Now().Add(time.Hour).Unix(),
		}, secret)

		req := httptest.NewRequest(http.MethodGet, "/", nil)
		req.Header.Set("Authorization", "Bearer "+token)

		userID, err := auth.ExtractUserIdFromRequest(req)
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if userID != 100 {
			t.Errorf("expected userID 100, got %d", userID)
		}
	})

	t.Run("X-User-Id header fallback", func(t *testing.T) {
		req := httptest.NewRequest(http.MethodGet, "/", nil)
		req.Header.Set("X-User-Id", "200")

		userID, err := auth.ExtractUserIdFromRequest(req)
		if err != nil {
			t.Fatalf("unexpected error: %v", err)
		}
		if userID != 200 {
			t.Errorf("expected userID 200, got %d", userID)
		}
	})

	t.Run("Missing auth headers", func(t *testing.T) {
		req := httptest.NewRequest(http.MethodGet, "/", nil)

		_, err := auth.ExtractUserIdFromRequest(req)
		if err != auth.ErrMissingAuth {
			t.Errorf("expected ErrMissingAuth, got %v", err)
		}
	})
}
