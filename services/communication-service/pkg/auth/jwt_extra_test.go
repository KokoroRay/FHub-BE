package auth

import (
	"crypto/hmac"
	"crypto/sha256"
	"encoding/base64"
	"encoding/json"
	"testing"
	"time"
)

func signCommTestJWT(t *testing.T, secret string, payload map[string]interface{}) string {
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

func TestValidateSecretKeyAndVerifyTokenComm(t *testing.T) {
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

	token := signCommTestJWT(t, validKey, map[string]interface{}{
		"sub":   "99",
		"email": "mod@fhub.com.vn",
		"role":  []string{"CommunityModerator"},
		"exp":   time.Now().Add(time.Hour).Unix(),
	})
	claims, err := VerifyToken(token, validKey)
	if err != nil {
		t.Fatalf("expected valid token, got error: %v", err)
	}
	if claims.Subject != "99" || len(claims.Roles) == 0 {
		t.Fatalf("expected Subject 99 with roles, got %+v", claims)
	}
	if _, err := VerifyToken("bad", validKey); err == nil {
		t.Fatalf("expected invalid token error")
	}
}
