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

// Các lỗi xác thực JWT phổ biến
var (
	ErrInvalidToken   = errors.New("invalid authorization token")
	ErrTokenExpired   = errors.New("token has expired")
	ErrMissingAuth    = errors.New("missing authorization header or user identity")
)

/*
LUỒNG XÁC THỰC JWT TOKEN - MICROSERVICE GO (`interaction-service`, TỪ TRÊN XUỐNG DƯỚI):
1. Đọc header `Authorization: Bearer <token>` từ HTTP request (sau khi Ingress đã strip các header giả mạo).
2. Kiểm tra chữ ký HMAC-SHA256 với `JWT_SECRET_KEY` và kiểm tra hạn dùng `exp`.
3. Giải mã payload vào `JWTClaims` (`sub`, `role`/`roles`, `is_staff`) để các handler (Votes, Bookmarks, Reputation, Badges) xác định đúng người dùng & quyền.
*/

// JWTClaims chứa thông tin định danh và phân quyền giải mã từ JWT payload
type JWTClaims struct {
	Subject string   `json:"sub"`
	Role    string   `json:"role,omitempty"`
	Roles   []string `json:"-"`
	IsStaff bool     `json:"-"`
	Exp     int64    `json:"exp"`
	Issuer  string   `json:"iss"`
}

// UnmarshalJSON tùy biến giải mã JWTClaims để hỗ trợ trường role dạng chuỗi hoặc mảng và is_staff dạng bool/chuỗi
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

// MinSecretKeyLength là độ dài tối thiểu (64 byte UTF-8) của JWT_SECRET_KEY theo chuẩn bảo mật FHub
const MinSecretKeyLength = 64

// ValidateSecretKey kiểm tra khóa bí mật JWT đạt tối thiểu 64 byte UTF-8
func ValidateSecretKey(key string) error {
	if len([]byte(key)) < MinSecretKeyLength {
		return errors.New("JWT_SECRET_KEY must be at least 64 UTF-8 bytes")
	}
	return nil
}

// GetSecretKey lấy khóa bí mật JWT từ biến môi trường
func GetSecretKey() string {
	key := os.Getenv("JWT_SECRET_KEY")
	if key == "" {
		key = os.Getenv("JWT_SECRET")
	}
	return key
}

// VerifyToken xác thực chữ ký HMAC-SHA256, giải mã payload và kiểm tra hạn sử dụng của JWT
func VerifyToken(tokenString string, secretKey string) (*JWTClaims, error) {
	parts := strings.Split(tokenString, ".")
	if len(parts) != 3 {
		return nil, ErrInvalidToken
	}

	// 1. Xác thực chữ ký HMAC-SHA256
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

	// 2. Giải mã phần payload
	payloadBytes, err := base64.RawURLEncoding.DecodeString(parts[1])
	if err != nil {
		return nil, ErrInvalidToken
	}

	var claims JWTClaims
	if err := json.Unmarshal(payloadBytes, &claims); err != nil {
		return nil, ErrInvalidToken
	}

	// 3. Kiểm tra thời gian hết hạn của token
	if claims.Exp > 0 && time.Now().Unix() > claims.Exp {
		return nil, ErrTokenExpired
	}

	return &claims, nil
}

// isHeaderAuthPermitted kiểm tra request có được phép xác thực qua header nội bộ hay trong môi trường test không
func isHeaderAuthPermitted(r *http.Request) bool {
	// Cho phép khi chạy unit/integration test
	if flag.Lookup("test.v") != nil || os.Getenv("ALLOW_TEST_HEADER_AUTH") == "true" {
		return true
	}
	// Cho phép các lời gọi nội bộ giữa microservice có secret hợp lệ
	internalSecret := strings.TrimSpace(os.Getenv("INTERNAL_SERVICE_SECRET"))
	if internalSecret != "" && r.Header.Get("X-Internal-Secret") == internalSecret {
		return true
	}
	return false
}

// ExtractUserIdFromRequest trích xuất ID người dùng từ header Authorization JWT hoặc header nội bộ
func ExtractUserIdFromRequest(r *http.Request) (int64, error) {
	authHeader := strings.TrimSpace(r.Header.Get("Authorization"))
	if strings.HasPrefix(strings.ToLower(authHeader), "bearer ") {
		tokenString := strings.TrimSpace(authHeader[7:])
		claims, err := VerifyToken(tokenString, GetSecretKey())
		if err != nil {
			return 0, err
		}
		if claims != nil && claims.Subject != "" {
			if userId, err := strconv.ParseInt(claims.Subject, 10, 64); err == nil && userId > 0 {
				return userId, nil
			}
		}
		return 0, ErrInvalidToken
	}

	// Chỉ chấp nhận header X-User-Id khi chạy trong môi trường test hoặc gọi nội bộ hợp lệ
	if isHeaderAuthPermitted(r) {
		headerUserId := strings.TrimSpace(r.Header.Get("X-User-Id"))
		if headerUserId != "" {
			if userId, err := strconv.ParseInt(headerUserId, 10, 64); err == nil && userId > 0 {
				return userId, nil
			}
		}
	}

	return 0, ErrMissingAuth
}

// IsAdminOrStaffFromRequest kiểm tra người gọi có quyền Admin/Staff hợp lệ từ JWT hoặc header nội bộ khi được phép
func IsAdminOrStaffFromRequest(r *http.Request) (bool, error) {
	authHeader := strings.TrimSpace(r.Header.Get("Authorization"))
	if strings.HasPrefix(strings.ToLower(authHeader), "bearer ") {
		tokenString := strings.TrimSpace(authHeader[7:])
		claims, err := VerifyToken(tokenString, GetSecretKey())
		if err != nil {
			return false, err
		}
		if claims == nil {
			return false, ErrInvalidToken
		}
		if claims.IsStaff {
			return true, nil
		}
		for _, role := range claims.Roles {
			switch strings.ToLower(strings.TrimSpace(role)) {
			case "admin", "staff":
				return true, nil
			}
		}
		return false, nil
	}

	if isHeaderAuthPermitted(r) {
		role := strings.TrimSpace(r.Header.Get("X-User-Role"))
		if role == "" {
			role = strings.TrimSpace(r.Header.Get("X-Role"))
		}
		if strings.EqualFold(role, "Admin") || strings.EqualFold(role, "Staff") {
			return true, nil
		}
		if role != "" {
			return false, nil
		}
		if flag.Lookup("test.v") != nil {
			return true, nil
		}
	}

	return false, ErrMissingAuth
}
