package domain

type Badge struct {
	BadgeID     int    `json:"badge_id" gorm:"primaryKey;autoIncrement;column:badge_id"`
	BadgeName   string `json:"badge_name" gorm:"type:varchar(255);not null;column:badge_name"`
	Description string `json:"description" gorm:"type:varchar(500);column:description"`
}

func (Badge) TableName() string {
	return "Badge"
}
