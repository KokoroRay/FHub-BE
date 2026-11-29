package ports

import (
	"context"
	"time"

	"github.com/fhub/communication-service/internal/core/domain"
)

// ─────────────────────────────────────────────────────────────────────────────
// Cổng & DTO cho Chặn người dùng (WBS 10.7, 10.8, 10.9 / UC13.7, UC13.8, UC13.9)
// ─────────────────────────────────────────────────────────────────────────────

// IBlockRepository định nghĩa các thao tác cơ sở dữ liệu liên quan đến Chặn người dùng.
type IBlockRepository interface {
	GetAccountByUserID(ctx context.Context, userID int64) (*domain.CommunicationAccount, error)
	GetOrCreateAccountByUserID(ctx context.Context, userID int64) (*domain.CommunicationAccount, error)
	GetAccountByID(ctx context.Context, accountID int64) (*domain.CommunicationAccount, error)

	GetBlock(ctx context.Context, blockerAccountId, blockedAccountId int64) (*domain.UserBlock, error)
	GetBlockByID(ctx context.Context, blockID int64) (*domain.UserBlock, error)
	ListBlockedUsers(ctx context.Context, blockerAccountId int64, pageNumber, pageSize int) ([]*domain.UserBlock, int64, error)
	CreateBlock(ctx context.Context, block *domain.UserBlock) error
	ReactivateBlock(ctx context.Context, blockerAccountId, blockedAccountId int64, reason *string) (*domain.UserBlock, error)
	UnblockUser(ctx context.Context, blockerAccountId, targetID int64) error
	IsBlockedBidirectional(ctx context.Context, accountId1, accountId2 int64) (bool, error)
}

// IBlockService định nghĩa các nghiệp vụ liên quan đến Chặn người dùng.
type IBlockService interface {
	ListBlockedUsers(ctx context.Context, userID int64, pageNumber, pageSize int) (*BlockedUserListResult, error)
	BlockUser(ctx context.Context, userID int64, req BlockUserRequest) (*domain.UserBlock, error)
	UnblockUser(ctx context.Context, userID int64, targetID int64) error
	IsBlockedBidirectional(ctx context.Context, accountId1, accountId2 int64) (bool, error)
}

// BlockUserRequest chứa dữ liệu đầu vào để chặn một người dùng.
type BlockUserRequest struct {
	TargetAccountId *int64  `json:"target_account_id,omitempty"`
	TargetUserId    *int64  `json:"target_user_id,omitempty"`
	Reason          *string `json:"reason,omitempty"`
}

// BlockedUserItem biểu diễn thông tin một người dùng bị chặn.
type BlockedUserItem struct {
	UserBlockId      int64      `json:"user_block_id"`
	BlockerAccountId int64      `json:"blocker_account_id"`
	BlockedAccountId int64      `json:"blocked_account_id"`
	BlockedUserId    *int64     `json:"blocked_user_id,omitempty"`
	BlockedStaffId   *int64     `json:"blocked_staff_id,omitempty"`
	Reason           *string    `json:"reason,omitempty"`
	CreatedAt        time.Time  `json:"created_at"`
	UnblockedAt      *time.Time `json:"unblocked_at,omitempty"`
}

// BlockedUserListResult kết quả trả về khi xem danh sách người dùng đã chặn.
type BlockedUserListResult struct {
	Items      []*BlockedUserItem `json:"items"`
	TotalCount int64              `json:"total_count"`
	PageNumber int                `json:"page_number"`
	PageSize   int                `json:"page_size"`
}

// ─────────────────────────────────────────────────────────────────────────────
// Cổng & DTO cho Hội thoại (WBS 10.1, 10.2, 10.3 / UC13.1, UC13.2, UC13.3)
// ─────────────────────────────────────────────────────────────────────────────

// IConversationRepository định nghĩa các thao tác cơ sở dữ liệu cho cuộc hội thoại.
type IConversationRepository interface {
	FindDirectConversationBetween(ctx context.Context, accountId1, accountId2 int64) (*domain.Conversation, error)
	CreateDirectConversation(ctx context.Context, conv *domain.Conversation, participantAccountIds []int64) (*domain.Conversation, error)
	ListConversationsForAccount(ctx context.Context, accountId int64, pageNumber, pageSize int) ([]*ConversationSummaryItem, int64, error)
	GetConversationByID(ctx context.Context, conversationId int64) (*domain.Conversation, error)
	GetParticipantsByConversationID(ctx context.Context, conversationId int64) ([]*domain.ConversationParticipant, error)
	IsParticipant(ctx context.Context, conversationId int64, accountId int64) (bool, error)
	DeleteConversationForAccount(ctx context.Context, conversationId int64, accountId int64) error
	ClearAllConversationsForAccount(ctx context.Context, accountId int64) error
}

// IConversationService định nghĩa các nghiệp vụ quản lý cuộc hội thoại trực tiếp.
type IConversationService interface {
	CreateConversation(ctx context.Context, userID int64, req CreateConversationRequest) (*ConversationDetailResult, error)
	ListConversations(ctx context.Context, userID int64, pageNumber, pageSize int) (*ConversationListResult, error)
	GetConversationDetail(ctx context.Context, userID int64, conversationId int64) (*ConversationDetailResult, error)
	DeleteConversation(ctx context.Context, userID int64, conversationId int64) error
	ClearAllConversations(ctx context.Context, userID int64) error
}

// CreateConversationRequest chứa dữ liệu đầu vào để tạo hoặc lấy cuộc hội thoại trực tiếp.
type CreateConversationRequest struct {
	TargetAccountId *int64  `json:"target_account_id,omitempty"`
	TargetUserId    *int64  `json:"target_user_id,omitempty"`
	InitialMessage  *string `json:"initial_message,omitempty"`
}

// ParticipantSummary biểu diễn thông tin tóm tắt của một thành viên trong hội thoại.
type ParticipantSummary struct {
	ConversationParticipantId int64      `json:"conversation_participant_id"`
	CommunicationAccountId    int64      `json:"communication_account_id"`
	UserId                    *int64     `json:"user_id,omitempty"`
	StaffId                   *int64     `json:"staff_id,omitempty"`
	JoinedAt                  time.Time  `json:"joined_at"`
	LastReadAt                *time.Time `json:"last_read_at,omitempty"`
	LastSeenAt                *time.Time `json:"last_seen_at,omitempty"`
	AllowDirectMessages       bool       `json:"allow_direct_messages"`
	IsMuted                   bool       `json:"is_muted"`
}

// ConversationSummaryItem biểu diễn mục tóm tắt hội thoại trong danh sách của người dùng.
type ConversationSummaryItem struct {
	ConversationId   int64               `json:"conversation_id"`
	ConversationType string              `json:"conversation_type"`
	Title            *string             `json:"title,omitempty"`
	IsActive         bool                `json:"is_active"`
	LastMessageAt    *time.Time          `json:"last_message_at,omitempty"`
	LastMessageBody  *string             `json:"last_message_body,omitempty"`
	LastMessageType  *string             `json:"last_message_type,omitempty"`
	LastMessageSender *int64             `json:"last_message_sender_id,omitempty"`
	UnreadCount      int64               `json:"unread_count"`
	OtherParticipant *ParticipantSummary `json:"other_participant,omitempty"`
	CreatedAt        time.Time           `json:"created_at"`
	UpdatedAt        time.Time           `json:"updated_at"`
}

// ConversationListResult chứa kết quả phân trang danh sách hội thoại.
type ConversationListResult struct {
	Items      []*ConversationSummaryItem `json:"items"`
	TotalCount int64                      `json:"total_count"`
	PageNumber int                        `json:"page_number"`
	PageSize   int                        `json:"page_size"`
}

// ConversationDetailResult chứa thông tin chi tiết một cuộc hội thoại kèm danh sách thành viên.
type ConversationDetailResult struct {
	ConversationId   int64                 `json:"conversation_id"`
	ConversationType string                `json:"conversation_type"`
	Title            *string               `json:"title,omitempty"`
	IsActive         bool                  `json:"is_active"`
	CreatedAt        time.Time             `json:"created_at"`
	UpdatedAt        time.Time             `json:"updated_at"`
	LastMessageAt    *time.Time            `json:"last_message_at,omitempty"`
	Participants     []*ParticipantSummary `json:"participants"`
	IsBlocked        bool                  `json:"is_blocked"`
}

// ─────────────────────────────────────────────────────────────────────────────
// Cổng & DTO cho Tin nhắn (WBS 10.4, 10.5, 10.6 / UC13.4, UC13.5, UC13.6)
// ─────────────────────────────────────────────────────────────────────────────

// IMessageRepository định nghĩa các thao tác cơ sở dữ liệu cho tin nhắn.
type IMessageRepository interface {
	CreateMessage(ctx context.Context, msg *domain.Message) error
	ListMessages(ctx context.Context, conversationId int64, pageNumber, pageSize int) ([]*domain.Message, int64, error)
	GetMessageByID(ctx context.Context, messageId int64) (*domain.Message, error)
	SoftDeleteMessage(ctx context.Context, messageId int64, senderAccountId int64) error
	UpdateLastReadAt(ctx context.Context, conversationId int64, accountId int64) error
	UpdateLastMessageAt(ctx context.Context, conversationId int64, sentAt time.Time) error
}

// IMessageService định nghĩa các nghiệp vụ gửi, xem và xóa tin nhắn.
type IMessageService interface {
	SendMessage(ctx context.Context, userID int64, conversationId int64, req SendMessageRequest) (*domain.Message, error)
	ListMessages(ctx context.Context, userID int64, conversationId int64, pageNumber, pageSize int) (*MessageListResult, error)
	DeleteMessage(ctx context.Context, userID int64, conversationId int64, messageId int64) error
}

// SendMessageRequest chứa dữ liệu đầu vào khi gửi một tin nhắn mới.
type SendMessageRequest struct {
	MessageType   string  `json:"message_type"`             // TEXT, IMAGE, FILE
	Body          *string `json:"body,omitempty"`
	AttachmentUrl *string `json:"attachment_url,omitempty"`
}

// MessageItem biểu diễn thông tin một tin nhắn trả về cho client.
type MessageItem struct {
	MessageId       int64      `json:"message_id"`
	ConversationId  int64      `json:"conversation_id"`
	SenderAccountId int64      `json:"sender_account_id"`
	MessageType     string     `json:"message_type"`
	Body            *string    `json:"body,omitempty"`
	AttachmentUrl   *string    `json:"attachment_url,omitempty"`
	Status          string     `json:"status"`
	SentAt          time.Time  `json:"sent_at"`
	EditedAt        *time.Time `json:"edited_at,omitempty"`
	DeletedAt       *time.Time `json:"deleted_at,omitempty"`
	IsMine          bool       `json:"is_mine"`
}

// MessageListResult chứa kết quả phân trang danh sách tin nhắn.
type MessageListResult struct {
	Items      []*MessageItem `json:"items"`
	TotalCount int64          `json:"total_count"`
	PageNumber int            `json:"page_number"`
	PageSize   int            `json:"page_size"`
}
