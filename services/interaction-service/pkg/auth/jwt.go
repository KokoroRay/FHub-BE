package auth

import (
	"crypto/hmac"
	"crypto/sha256"
	"encoding/base64"
	"encoding/json"
	"errors"
	"net/http"
	"os"
	"strconv"
	"strings"
	"time"
)

var (
	ErrInvalidToken   = errors.New("invalid authorization token")
	ErrTokenExpired   = errors.New("token has expired")
	ErrMissingAuth    = errors.New("missing authorization header or user identity")
)

type JWTClaims struct {
	Subject string `json:"sub"`
	Role    string `json:"role"`
	Exp     int64  `json:"exp"`
	Issuer  string `json:"iss"`
}

// GetSecretKey retrieves the secret key from environment or default production fallback
func GetSecretKey() string {
	key := os.Getenv("JWT_SECRET_KEY")
	if key == "" {
		key = "FHub_Enterprise_Identity_Secret_Key_For_Jwt_Signing_Must_Be_Long_Enough_2026!"
	}
	return key
}

// VerifyToken verifies an HMAC-SHA256 JWT token using standard RFC 7519
func VerifyToken(tokenString string, secretKey string) (*JWTClaims, error) {
	parts := strings.Split(tokenString, ".")
	if len(parts) != 3 {
		return nil, ErrInvalidToken
	}

	// 1. Verify signature
	contentToSign := parts[0] + "." + parts[1]
	mac := hmac.New(sha256.New, []byte(secretKey))
	mac.Write([]byte(contentToSign))
	expectedSignature := mac.Sum(nil)

	actualSignature, err := base64.RawURLEncoding.DecodeString(parts[2])
	if err != nil {
		return nil, ErrInvalidToken
	}

	if !hmac.Equal(actualSignature, expectedSignature) {
		return nil, ErrInvalidToken
	}

	// 2. Decode payload
	payloadBytes, err := base64.RawURLEncoding.DecodeString(parts[1])
	if err != nil {
		return nil, ErrInvalidToken
	}

	var claims JWTClaims
	if err := json.Unmarshal(payloadBytes, &claims); err != nil {
		return nil, ErrInvalidToken
	}

	// 3. Verify expiration
	if claims.Exp > 0 && time.Now().Unix() > claims.Exp {
		return nil, ErrTokenExpired
	}

	return &claims, nil
}

// ExtractUserIdFromRequest extracts the user ID from either JWT Authorization header or X-User-Id header
func ExtractUserIdFromRequest(r *http.Request) (int64, error) {
	authHeader := strings.TrimSpace(r.Header.Get("Authorization"))
	if strings.HasPrefix(strings.ToLower(authHeader), "bearer ") {
		tokenString := strings.TrimSpace(authHeader[7:])
		claims, err := VerifyToken(tokenString, GetSecretKey())
		if err == nil && claims != nil && claims.Subject != "" {
			if userId, err := strconv.ParseInt(claims.Subject, 10, 64); err == nil && userId > 0 {
				return userId, nil
			}
		}
	}

	// Fallback to internal gateway header
	headerUserId := strings.TrimSpace(r.Header.Get("X-User-Id"))
	if headerUserId != "" {
		if userId, err := strconv.ParseInt(headerUserId, 10, 64); err == nil && userId > 0 {
			return userId, nil
		}
	}

	return 0, ErrMissingAuth
}
