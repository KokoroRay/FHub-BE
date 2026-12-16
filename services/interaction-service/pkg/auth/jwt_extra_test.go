package auth

import (
	"crypto/hmac"
	"crypto/sha256"
	"encoding/base64"
	"encoding/json"
	"testing"
	"time"
)

func signTestJWT(t *testing.T, secret string, payload map[string]interface{}) string {
	t.Helper()
	headerB64 := base64.RawURLEncoding.EncodeToString([]byte(`{"alg":"HS256","typ":"JWT"}`))
	payloadBytes, err := json.Marshal(payload)
	if err != nil {
		t.Fatalf("marshal payload: %v", err)
	}
	payloadB64 := base64.RawURLEncoding.EncodeToString(payloadBytes)
	content := headerB64 + "." + payloadB64
	mac := hmac.New(sha256.New, []byte(secret))
	mac.Write([]byte(content))
	sig := base64.RawURLEncoding.EncodeToString(mac.Sum(nil))
	return content + "." + sig
}

func TestValidateSecretKeyAndVerifyToken(t *testing.T) {
	if err := ValidateSecretKey("short-key"); err == nil {
		t.Fatalf("expected error for secret key shorter than 64 bytes")
	}
	validKey := "FHub_Enterprise_Identity_Secret_Key_For_Jwt_Signing_Must_Be_Long_Enough_2026!"
	if err := ValidateSecretKey(validKey); err != nil {
		t.Fatalf("unexpected error for valid 64+ byte key: %v", err)
	}

	t.Setenv("JWT_SECRET_KEY", validKey)
	if got := GetSecretKey(); got != validKey {
		t.Fatalf("expected %s, got %s", validKey, got)
	}

	token := signTestJWT(t, validKey, map[string]interface{}{
		"sub":   "42",
		"email": "student@fpt.edu.vn",
		"role":  []string{"Student"},
		"exp":   time.Now().Add(time.Hour).Unix(),
	})
	claims, err := VerifyToken(token, validKey)
	if err != nil {
		t.Fatalf("expected valid token, got error: %v", err)
	}
	if claims.Subject != "42" {
		t.Fatalf("expected Subject 42, got %s", claims.Subject)
	}

	if _, err := VerifyToken("malformed.token", validKey); err == nil {
		t.Fatalf("expected error for malformed token")
	}
	if _, err := VerifyToken(token, "wrong-secret-key-00000000000000000000000000000000000000000000000000"); err == nil {
		t.Fatalf("expected signature verification failure")
	}

	expired := signTestJWT(t, validKey, map[string]interface{}{
		"sub": "42",
		"exp": time.Now().Add(-time.Hour).Unix(),
	})
	if _, err := VerifyToken(expired, validKey); err == nil {
		t.Fatalf("expected expired token error")
	}
}
