package domain

import "time"

type Endorsement struct {
	EndorsementID int       `json:"endorsement_id" gorm:"primaryKey;autoIncrement;column:endorsementid"`
	TargetItemID  int       `json:"target_item_id" gorm:"not null;column:targetitemid;index"`
	EndorserID    int       `json:"endorser_id" gorm:"not null;column:endorserid"`
	ExpertiseArea string    `json:"expertise_area" gorm:"type:varchar(100);column:expertisearea"`
	CreatedAt     time.Time `json:"created_at" gorm:"not null;column:createdat;default:CURRENT_TIMESTAMP"`
}

func (Endorsement) TableName() string {
	return "interaction_endorsement"
}
