package domain

import "time"

// ConversationParticipant lưu thông tin thành viên tham gia một cuộc hội thoại và trạng thái đọc/tắt tiếng
type ConversationParticipant struct {
	ConversationParticipantId int64                 `json:"conversation_participant_id" gorm:"primaryKey;autoIncrement;column:ConversationParticipantId"`
	CommunicationAccountId    int64                 `json:"communication_account_id" gorm:"not null;uniqueIndex:uq_convoparticipants_conversationid_commaccountid,priority:2;column:CommunicationAccountId"`
	ConversationId            int64                 `json:"conversation_id" gorm:"not null;uniqueIndex:uq_convoparticipants_conversationid_commaccountid,priority:1;column:ConversationId"`
	JoinedAt                  time.Time             `json:"joined_at" gorm:"type:timestamp;not null;default:CURRENT_TIMESTAMP;column:JoinedAt"`
	LeftAt                    *time.Time            `json:"left_at,omitempty" gorm:"type:timestamp;column:LeftAt"`
	LastReadAt                *time.Time            `json:"last_read_at,omitempty" gorm:"type:timestamp;column:LastReadAt"`
	IsMuted                   bool                  `json:"is_muted" gorm:"not null;default:false;column:IsMuted"`
	CommunicationAccount      *CommunicationAccount `json:"communication_account,omitempty" gorm:"foreignKey:CommunicationAccountId;references:CommunicationAccountId;belongsTo"`
	Conversation              *Conversation         `json:"conversation,omitempty" gorm:"foreignKey:ConversationId;references:ConversationId;belongsTo"`
}
