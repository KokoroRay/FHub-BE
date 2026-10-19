package services

import "errors"

// Sentinel errors cho Direct Message & User Blocking Management
var (
	// ErrCannotBlockSelf trả về khi người dùng tự chặn chính mình.
	ErrCannotBlockSelf = errors.New("cannot block yourself")

	// ErrCannotMessageSelf trả về khi người dùng tự tạo cuộc trò chuyện với chính mình.
	ErrCannotMessageSelf = errors.New("cannot create conversation with yourself")

	// ErrAlreadyBlocked trả về khi đối phương đã nằm trong danh sách chặn.
	ErrAlreadyBlocked = errors.New("user is already blocked")

	// ErrBlockNotFound trả về khi không tìm thấy bản ghi chặn để bỏ chặn.
	ErrBlockNotFound = errors.New("block record not found")

	// ErrTargetNotFound trả về khi không tìm thấy người dùng hoặc tài khoản mục tiêu.
	ErrTargetNotFound = errors.New("target user or account not found")

	// ErrUserBlocked (MSG-32) trả về khi có quan hệ chặn 2 chiều giữa 2 người dùng.
	ErrUserBlocked = errors.New("you cannot send messages to this user")

	// ErrDirectMessageDisabled trả về khi người nhận đã tắt tính năng nhận tin nhắn trực tiếp.
	ErrDirectMessageDisabled = errors.New("recipient has disabled direct messages")

	// ErrNotParticipant (BR-35) trả về khi người dùng không phải là thành viên của cuộc trò chuyện.
	ErrNotParticipant = errors.New("you are not a participant of this conversation")

	// ErrConversationNotFound trả về khi cuộc trò chuyện không tồn tại.
	ErrConversationNotFound = errors.New("conversation not found")

	// ErrMessageNotFound trả về khi không tìm thấy tin nhắn.
	ErrMessageNotFound = errors.New("message not found")

	// ErrUnauthorizedDelete (BR-37) trả về khi người dùng cố gắng thu hồi tin nhắn của người khác.
	ErrUnauthorizedDelete = errors.New("you can only delete your own messages")

	// ErrMessageValidation trả về khi nội dung tin nhắn không hợp lệ.
	ErrMessageValidation = errors.New("message body or attachment is required")
)
