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
	// Các lỗi xác thực JWT tiêu chuẩn
	ErrInvalidToken = errors.New("invalid authorization token")
	ErrTokenExpired = errors.New("token has expired")
	ErrMissingAuth  = errors.New("missing authorization header or user identity")
)

/*
LUỒNG XÁC THỰC JWT TOKEN - MICROSERVICE GO (`communication-service`, TỪ TRÊN XUỐNG DƯỚI):
1. Đọc header `Authorization: Bearer <token>` (hoặc query token khi nâng cấp WebSocket `/api/communication/ws`).
2. Tự xác thực chữ ký HMAC-SHA256 bằng `JWT_SECRET_KEY`, kiểm tra thời hạn `exp` (`ErrTokenExpired` / `ErrInvalidToken`).
3. Giải mã payload vào `JWTClaims`: trích xuất `sub` (UserId/StaffId), `role`/`roles` (dạng chuỗi hoặc mảng) và `is_staff` để handler phân quyền.
*/

// JWTClaims chứa thông tin định danh và phân quyền giải mã từ payload của JWT
type JWTClaims struct {
	Subject string   `json:"sub"`
	Role    string   `json:"role,omitempty"`
	Roles   []string `json:"-"`
	IsStaff bool     `json:"-"`
	Exp     int64    `json:"exp"`
	Issuer  string   `json:"iss"`
}

// UnmarshalJSON giải mã linh hoạt các trường role (chuỗi hoặc mảng) và is_staff (bool hoặc chuỗi)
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

	// Hỗ trợ claim role ở cả dạng một chuỗi đơn lẫn mảng chuỗi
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

	// Hỗ trợ claim is_staff ở cả dạng boolean lẫn chuỗi "true"/"false"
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

// HasSchoolRepRole kiểm tra người dùng có vai trò School Representative hay không
func (c *JWTClaims) HasSchoolRepRole() bool {
	if c == nil {
		return false
	}
	for _, r := range c.Roles {
		switch strings.ToLower(strings.TrimSpace(r)) {
		case "schoolrepresentative", "school representative", "schoolrep":
			return true
		}
	}
	return false
}

// HasStaffRole kiểm tra người dùng có thuộc nhóm quyền nhân viên/quản trị hay không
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

// MinSecretKeyLength là độ dài tối thiểu (64 byte UTF-8) của JWT_SECRET_KEY theo chuẩn bảo mật FHub
const MinSecretKeyLength = 64

// ValidateSecretKey kiểm tra khóa bí mật JWT đạt tối thiểu 64 byte UTF-8
func ValidateSecretKey(key string) error {
	if len([]byte(key)) < MinSecretKeyLength {
		return errors.New("JWT_SECRET_KEY must be at least 64 UTF-8 bytes")
	}
	return nil
}

// GetSecretKey lấy khóa bí mật ký JWT từ biến môi trường hoặc dùng khóa mặc định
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

// VerifyToken xác thực chữ ký HMAC-SHA256, giải mã payload và kiểm tra hạn sử dụng của JWT
func VerifyToken(tokenString string, secretKey string) (*JWTClaims, error) {
	parts := strings.Split(tokenString, ".")
	if len(parts) != 3 {
		return nil, ErrInvalidToken
	}

	// Tính và đối chiếu chữ ký HMAC-SHA256 của header.payload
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

	// Giải mã payload và kiểm tra thời điểm hết hạn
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

// isHeaderAuthPermitted kiểm tra request có được phép xác thực qua header nội bộ/test hay không
func isHeaderAuthPermitted(r *http.Request) bool {
	// Cho phép trong môi trường chạy unit/integration test
	if flag.Lookup("test.v") != nil || os.Getenv("ALLOW_TEST_HEADER_AUTH") == "true" {
		return true
	}
	// Cho phép các lời gọi nội bộ giữa microservice có kèm secret chia sẻ
	internalSecret := strings.TrimSpace(os.Getenv("INTERNAL_SERVICE_SECRET"))
	if internalSecret != "" && r.Header.Get("X-Internal-Secret") == internalSecret {
		return true
	}
	return false
}

// ExtractClaimsFromRequest trích xuất và xác thực JWTClaims từ header Authorization, query param hoặc header nội bộ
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

	// Từ chối X-User-Id do client bên ngoài gửi lên trừ khi thuộc ngữ cảnh test hoặc nội bộ hợp lệ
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

// ExtractUserIdFromRequest lấy và chuyển đổi UserId dạng int64 dương từ thông tin xác thực của HTTP request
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
