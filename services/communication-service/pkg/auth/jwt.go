package auth

import (
	"crypto/hmac"
	"crypto/sha256"
	"encoding/base64"
	"encoding/json"
	"errors"
	"flag"
	"net/http"
	"os"
	"strconv"
	"strings"
	"time"
)

var (
	ErrInvalidToken = errors.New("invalid authorization token")
	ErrTokenExpired = errors.New("token has expired")
	ErrMissingAuth  = errors.New("missing authorization header or user identity")
)

type JWTClaims struct {
	Subject string   `json:"sub"`
	Role    string   `json:"role,omitempty"`
	Roles   []string `json:"-"`
	IsStaff bool     `json:"-"`
	Exp     int64    `json:"exp"`
	Issuer  string   `json:"iss"`
}

func (c *JWTClaims) UnmarshalJSON(data []byte) error {
	var raw struct {
		Subject string          `json:"sub"`
		Role    json.RawMessage `json:"role"`
		IsStaff json.RawMessage `json:"is_staff"`
		Exp     int64           `json:"exp"`
		Issuer  string          `json:"iss"`
	}
	if err := json.Unmarshal(data, &raw); err != nil {
		return err
	}
	c.Subject = raw.Subject
	c.Exp = raw.Exp
	c.Issuer = raw.Issuer

	if len(raw.Role) > 0 {
		var single string
		if err := json.Unmarshal(raw.Role, &single); err == nil {
			if single != "" {
				c.Role = single
				c.Roles = []string{single}
			}
		} else {
			var multi []string
			if err := json.Unmarshal(raw.Role, &multi); err == nil && len(multi) > 0 {
				c.Roles = multi
				c.Role = multi[0]
			}
		}
	}

	if len(raw.IsStaff) > 0 {
		var b bool
		if err := json.Unmarshal(raw.IsStaff, &b); err == nil {
			c.IsStaff = b
		} else {
			var s string
			if err := json.Unmarshal(raw.IsStaff, &s); err == nil {
				c.IsStaff = strings.EqualFold(s, "true")
			}
		}
	}

	return nil
}

func (c *JWTClaims) HasStaffRole() bool {
	if c == nil {
		return false
	}
	if c.IsStaff {
		return true
	}
	for _, r := range c.Roles {
		switch strings.ToLower(strings.TrimSpace(r)) {
		case "admin", "staff", "schoolrepresentative", "school representative", "schoolrep", "communitymoderator", "moderator":
			return true
		}
	}
	return false
}

func GetSecretKey() string {
	key := os.Getenv("JWT_SECRET_KEY")
	if key == "" {
		key = os.Getenv("JWT_SECRET")
	}
	if key == "" {
		key = "FHub_Enterprise_Identity_Secret_Key_For_Jwt_Signing_Must_Be_Long_Enough_2026!"
	}
	return key
}

func VerifyToken(tokenString string, secretKey string) (*JWTClaims, error) {
	parts := strings.Split(tokenString, ".")
	if len(parts) != 3 {
		return nil, ErrInvalidToken
	}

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

	payloadBytes, err := base64.RawURLEncoding.DecodeString(parts[1])
	if err != nil {
		return nil, ErrInvalidToken
	}

	var claims JWTClaims
	if err := json.Unmarshal(payloadBytes, &claims); err != nil {
		return nil, ErrInvalidToken
	}

	if claims.Exp > 0 && time.Now().Unix() > claims.Exp {
		return nil, ErrTokenExpired
	}

	return &claims, nil
}

func isHeaderAuthPermitted(r *http.Request) bool {
	// Permitted during unit/integration tests
	if flag.Lookup("test.v") != nil || os.Getenv("ALLOW_TEST_HEADER_AUTH") == "true" {
		return true
	}
	// Permitted for trusted internal microservice calls with shared secret
	internalSecret := strings.TrimSpace(os.Getenv("INTERNAL_SERVICE_SECRET"))
	if internalSecret != "" && r.Header.Get("X-Internal-Secret") == internalSecret {
		return true
	}
	return false
}

func ExtractClaimsFromRequest(r *http.Request) (*JWTClaims, error) {
	var tokenString string
	authHeader := strings.TrimSpace(r.Header.Get("Authorization"))
	if strings.HasPrefix(strings.ToLower(authHeader), "bearer ") {
		tokenString = strings.TrimSpace(authHeader[7:])
	} else if qToken := strings.TrimSpace(r.URL.Query().Get("token")); qToken != "" {
		tokenString = qToken
	} else if qToken := strings.TrimSpace(r.URL.Query().Get("access_token")); qToken != "" {
		tokenString = qToken
	}

	if tokenString != "" {
		secretKey := GetSecretKey()
		claims, err := VerifyToken(tokenString, secretKey)
		if err != nil {
			return nil, err
		}
		return claims, nil
	}

	// Reject external client-supplied X-User-Id unless running in authorized test or internal context
	if isHeaderAuthPermitted(r) {
		headerUserId := strings.TrimSpace(r.Header.Get("X-User-Id"))
		if headerUserId == "" {
			headerUserId = strings.TrimSpace(r.URL.Query().Get("userId"))
		}
		if headerUserId != "" {
			role := strings.TrimSpace(r.Header.Get("X-User-Role"))
			if role == "" {
				role = strings.TrimSpace(r.URL.Query().Get("role"))
			}
			if role == "" {
				role = "Student"
			}
			return &JWTClaims{
				Subject: headerUserId,
				Role:    role,
			}, nil
		}
	}

	return nil, ErrMissingAuth
}

func ExtractUserIdFromRequest(r *http.Request) (int64, error) {
	claims, err := ExtractClaimsFromRequest(r)
	if err == nil && claims != nil && claims.Subject != "" {
		if userId, parseErr := strconv.ParseInt(claims.Subject, 10, 64); parseErr == nil && userId > 0 {
			return userId, nil
		}
		return 0, ErrInvalidToken
	}

	return 0, err
}
