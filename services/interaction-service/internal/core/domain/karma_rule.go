package domain

type KarmaRule struct {
	ID          string `json:"id"`
	ActionType  string `json:"action_type"`
	KarmaPoints int    `json:"karma_points"`
}
