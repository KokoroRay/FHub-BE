package repositories_test

import (
	"bufio"
	"context"
	"fmt"
	"os"
	"path/filepath"
	"strings"
	"testing"
	"time"

	"github.com/fhub/communication-service/internal/adapters/repositories"
	"github.com/fhub/communication-service/internal/core/domain"
	"github.com/fhub/communication-service/internal/core/ports"
	"github.com/stretchr/testify/assert"
	"github.com/stretchr/testify/require"
	"gorm.io/driver/postgres"
	"gorm.io/gorm"
	"gorm.io/gorm/logger"
	"gorm.io/gorm/schema"
)

func openTempCommPostgres(t *testing.T) *gorm.DB {
	t.Helper()
	beRoot := filepath.Join("..", "..", "..", "..", "..")
	env := map[string]string{}
	if f, err := os.Open(filepath.Join(beRoot, ".env")); err == nil {
		sc := bufio.NewScanner(f)
		for sc.Scan() {
			parts := strings.SplitN(strings.TrimSpace(sc.Text()), "=", 2)
			if len(parts) == 2 {
				env[strings.TrimSpace(parts[0])] = strings.Trim(strings.TrimSpace(parts[1]), `"'`)
			}
		}
		f.Close()
	}
	pwd := os.Getenv("POSTGRES_PASSWORD")
	if pwd == "" {
		pwd = env["POSTGRES_PASSWORD"]
	}
	if pwd == "" {
		t.Skip("POSTGRES_PASSWORD not configured; skipping PostgreSQL repository tests")
	}
	user := env["POSTGRES_USER"]
	if user == "" {
		user = "postgres"
	}
	port := env["DB_PORT"]
	if port == "" {
		port = "5432"
	}

	adminDSN := fmt.Sprintf("host=localhost port=%s user=%s password=%s dbname=postgres sslmode=disable", port, user, pwd)
	adminDB, err := gorm.Open(postgres.Open(adminDSN), &gorm.Config{Logger: logger.Discard})
	if err != nil {
		t.Skipf("Local PostgreSQL unreachable: %v", err)
	}
	sqlAdmin, err := adminDB.DB()
	require.NoError(t, err)

	dbName := fmt.Sprintf("fhub_comm_test_%d", time.Now().UnixNano())
	require.NoError(t, adminDB.Exec(fmt.Sprintf(`CREATE DATABASE "%s"`, dbName)).Error)
	t.Cleanup(func() {
		_ = adminDB.Exec(fmt.Sprintf(`DROP DATABASE IF EXISTS "%s" WITH (FORCE)`, dbName)).Error
		_ = sqlAdmin.Close()
	})

	testDSN := fmt.Sprintf("host=localhost port=%s user=%s password=%s dbname=%s sslmode=disable", port, user, pwd, dbName)
	db, err := gorm.Open(postgres.Open(testDSN), &gorm.Config{
		Logger: logger.Discard,
		NamingStrategy: schema.NamingStrategy{
			TablePrefix: "Communication.",
			NoLowerCase: true,
		},
	})
	require.NoError(t, err)
	sqlTest, err := db.DB()
	require.NoError(t, err)
	t.Cleanup(func() { _ = sqlTest.Close() })

	initSQL, err := os.ReadFile(filepath.Join(beRoot, "deploy", "init-db.sql"))
	require.NoError(t, err)
	require.NoError(t, db.Exec(string(initSQL)).Error)
	return db
}

func TestCommunicationRepositories_PostgresEndToEnd(t *testing.T) {
	db := openTempCommPostgres(t)
	ctx := context.Background()

	// 1. BlockRepository (also creates CommunicationAccounts)
	blockRepo := repositories.NewBlockRepository(db)
	acc1, err := blockRepo.GetOrCreateAccountByUserID(ctx, 201)
	require.NoError(t, err)
	acc2, err := blockRepo.GetOrCreateAccountByUserID(ctx, 202)
	require.NoError(t, err)

	gotAcc1, err := blockRepo.GetAccountByUserID(ctx, 201)
	require.NoError(t, err)
	require.NotNil(t, gotAcc1)
	gotAccByID, err := blockRepo.GetAccountByID(ctx, acc1.CommunicationAccountId)
	require.NoError(t, err)
	require.NotNil(t, gotAccByID)

	reason := "spam"
	blk := &domain.UserBlock{BlockerAccountId: acc1.CommunicationAccountId, BlockedAccountId: acc2.CommunicationAccountId, Reason: &reason, CreatedAt: time.Now()}
	require.NoError(t, blockRepo.CreateBlock(ctx, blk))

	gotBlk, err := blockRepo.GetBlock(ctx, acc1.CommunicationAccountId, acc2.CommunicationAccountId)
	require.NoError(t, err)
	require.NotNil(t, gotBlk)
	gotBlkID, err := blockRepo.GetBlockByID(ctx, blk.UserBlockId)
	require.NoError(t, err)
	require.NotNil(t, gotBlkID)

	blockedList, blockedTotal, err := blockRepo.ListBlockedUsers(ctx, acc1.CommunicationAccountId, 1, 10)
	require.NoError(t, err)
	assert.Equal(t, int64(1), blockedTotal)
	assert.Len(t, blockedList, 1)

	isBlocked, err := blockRepo.IsBlockedBidirectional(ctx, acc1.CommunicationAccountId, acc2.CommunicationAccountId)
	require.NoError(t, err)
	assert.True(t, isBlocked)

	require.NoError(t, blockRepo.UnblockUser(ctx, acc1.CommunicationAccountId, acc2.CommunicationAccountId))
	newReason := "spam again"
	reactivated, err := blockRepo.ReactivateBlock(ctx, acc1.CommunicationAccountId, acc2.CommunicationAccountId, &newReason)
	require.NoError(t, err)
	assert.Nil(t, reactivated.UnblockedAt)
	require.NoError(t, blockRepo.UnblockUser(ctx, acc1.CommunicationAccountId, acc2.CommunicationAccountId))

	// 2. CampaignRepository
	campRepo := repositories.NewCampaignRepository(db)
	// Seed a staff CommunicationAccount
	staffID := int64(301)
	staffAcc := &domain.CommunicationAccount{StaffId: &staffID, IsActive: true, CreatedAt: time.Now(), UpdatedAt: time.Now()}
	require.NoError(t, db.Create(staffAcc).Error)

	gotStaff, err := campRepo.GetAccountByStaffID(ctx, 301)
	require.NoError(t, err)
	require.NotNil(t, gotStaff)
	gotUserAcc, err := campRepo.GetAccountByUserID(ctx, 201)
	require.NoError(t, err)
	require.NotNil(t, gotUserAcc)

	now := time.Now()
	camp := &domain.NotificationCampaign{
		CreatedByAccountId: staffAcc.CommunicationAccountId,
		CampaignType:       "OFFICIAL_BROADCAST",
		Title:              "Exam Schedule",
		Body:               "Final exam starts next week",
		AudienceType:       "ALL",
		DeliveryChannels:   "IN_APP",
		IsMandatory:        true,
		Status:             "SENT",
		SentAt:             &now,
		CreatedAt:          now,
		UpdatedAt:          now,
	}
	require.NoError(t, campRepo.Create(ctx, camp))
	gotCamp, err := campRepo.GetByID(ctx, camp.NotificationCampaignId)
	require.NoError(t, err)
	require.NotNil(t, gotCamp)
	camp.Title = "Exam Schedule Updated"
	require.NoError(t, campRepo.Update(ctx, camp))

	camps, campTotal, err := campRepo.List(ctx, ports.BroadcastFilter{OwnerAccountID: staffAcc.CommunicationAccountId, Status: "SENT", Search: "Exam", PageNumber: 1, PageSize: 10})
	require.NoError(t, err)
	assert.Equal(t, int64(1), campTotal)
	assert.Len(t, camps, 1)

	isMand := true
	isReadFalse := false
	sItems, sTotal, sUnread, err := campRepo.ListForStudent(ctx, ports.StudentBroadcastFilter{
		AccountID:   acc1.CommunicationAccountId,
		Search:      "Exam",
		IsMandatory: &isMand,
		IsRead:      &isReadFalse,
		PageNumber:  1,
		PageSize:    10,
	})
	require.NoError(t, err)
	assert.GreaterOrEqual(t, sTotal, int64(1))
	assert.GreaterOrEqual(t, sUnread, int64(1))
	assert.NotEmpty(t, sItems)

	detail, err := campRepo.GetDetailForStudent(ctx, camp.NotificationCampaignId, acc1.CommunicationAccountId, nil, nil, nil)
	require.NoError(t, err)
	require.NotNil(t, detail)
	require.NoError(t, campRepo.MarkAsReadForStudent(ctx, camp.NotificationCampaignId, acc1.CommunicationAccountId))

	// 3. ConversationRepository & 4. MessageRepository
	convRepo := repositories.NewConversationRepository(db)
	conv := &domain.Conversation{CreatedByAccountId: acc1.CommunicationAccountId, ConversationType: "DIRECT", IsActive: true, CreatedAt: now, UpdatedAt: now}
	createdConv, err := convRepo.CreateDirectConversation(ctx, conv, []int64{acc1.CommunicationAccountId, acc2.CommunicationAccountId})
	require.NoError(t, err)
	foundBetween, err := convRepo.FindDirectConversationBetween(ctx, acc1.CommunicationAccountId, acc2.CommunicationAccountId)
	require.NoError(t, err)
	require.NotNil(t, foundBetween)
	gotConv, err := convRepo.GetConversationByID(ctx, createdConv.ConversationId)
	require.NoError(t, err)
	require.NotNil(t, gotConv)
	parts, err := convRepo.GetParticipantsByConversationID(ctx, createdConv.ConversationId)
	require.NoError(t, err)
	assert.Len(t, parts, 2)
	isPart, err := convRepo.IsParticipant(ctx, createdConv.ConversationId, acc1.CommunicationAccountId)
	require.NoError(t, err)
	assert.True(t, isPart)

	msgRepo := repositories.NewMessageRepository(db)
	body := "Hello from test"
	msg := &domain.Message{ConversationId: createdConv.ConversationId, SenderAccountId: acc1.CommunicationAccountId, MessageType: "TEXT", Body: &body, Status: "SENT", SentAt: now}
	require.NoError(t, msgRepo.CreateMessage(ctx, msg))
	require.NoError(t, msgRepo.UpdateLastMessageAt(ctx, createdConv.ConversationId, now))
	require.NoError(t, msgRepo.UpdateLastReadAt(ctx, createdConv.ConversationId, acc1.CommunicationAccountId))
	gotMsg, err := msgRepo.GetMessageByID(ctx, msg.MessageId)
	require.NoError(t, err)
	require.NotNil(t, gotMsg)
	msgs, msgTotal, err := msgRepo.ListMessages(ctx, createdConv.ConversationId, 1, 20)
	require.NoError(t, err)
	assert.Equal(t, int64(1), msgTotal)
	assert.Len(t, msgs, 1)
	require.NoError(t, msgRepo.SoftDeleteMessage(ctx, msg.MessageId, acc1.CommunicationAccountId))

	convs, convTotal, err := convRepo.ListConversationsForAccount(ctx, acc1.CommunicationAccountId, 1, 10)
	require.NoError(t, err)
	assert.Equal(t, int64(1), convTotal)
	assert.Len(t, convs, 1)

	require.NoError(t, convRepo.DeleteConversationForAccount(ctx, createdConv.ConversationId, acc1.CommunicationAccountId))
	require.NoError(t, convRepo.ClearAllConversationsForAccount(ctx, acc2.CommunicationAccountId))

	// 5. NotificationRepository & 6. DeliveryRepository
	notifRepo := repositories.NewNotificationRepository(db)
	nAcc, err := notifRepo.GetOrCreateAccountByUserID(ctx, 201)
	require.NoError(t, err)
	require.NotNil(t, nAcc)
	nAcc2, err := notifRepo.GetAccountByUserID(ctx, 201)
	require.NoError(t, err)
	require.NotNil(t, nAcc2)

	notif := &domain.Notification{
		RecipientAccountId: acc1.CommunicationAccountId,
		NotificationType:   "SYSTEM",
		Title:              "Welcome",
		Body:               "Welcome to FHub",
		IsRead:             false,
		CreatedAt:          now,
	}
	require.NoError(t, notifRepo.CreateNotification(ctx, notif))
	gotNotif, err := notifRepo.GetNotificationByID(ctx, notif.NotificationId)
	require.NoError(t, err)
	require.NotNil(t, gotNotif)
	unread, err := notifRepo.CountUnread(ctx, acc1.CommunicationAccountId)
	require.NoError(t, err)
	assert.GreaterOrEqual(t, unread, int64(1))
	nList, nTotal, err := notifRepo.ListNotifications(ctx, ports.NotificationFilter{AccountID: acc1.CommunicationAccountId, IsRead: &isReadFalse, Type: "SYSTEM", PageNumber: 1, PageSize: 10})
	require.NoError(t, err)
	assert.GreaterOrEqual(t, nTotal, int64(1))
	assert.NotEmpty(t, nList)

	// DeliveryRepository
	delivRepo := repositories.NewDeliveryRepository(db)
	deliv := &domain.NotificationDelivery{NotificationId: notif.NotificationId, Channel: "EMAIL", DeliveryStatus: "PENDING", AttemptCount: 0, CreatedAt: now}
	require.NoError(t, db.Create(deliv).Error)
	pending, err := delivRepo.FetchPendingDeliveriesWithLock(ctx, 10)
	require.NoError(t, err)
	assert.NotEmpty(t, pending)
	deliv.DeliveryStatus = "SENT"
	deliv.AttemptCount = 1
	require.NoError(t, delivRepo.UpdateDeliveryStatus(ctx, deliv))
	prefs, err := delivRepo.GetAccountPreferences(ctx, acc1.CommunicationAccountId)
	require.NoError(t, err)
	require.NotNil(t, prefs)

	require.NoError(t, notifRepo.MarkAsRead(ctx, notif.NotificationId, acc1.CommunicationAccountId))
	_, err = notifRepo.MarkAllAsRead(ctx, acc1.CommunicationAccountId)
	require.NoError(t, err)

	notif2 := &domain.Notification{RecipientAccountId: acc1.CommunicationAccountId, NotificationType: "SYSTEM", Title: "Temp", Body: "Delete me", IsRead: false, CreatedAt: now}
	require.NoError(t, notifRepo.CreateNotification(ctx, notif2))
	require.NoError(t, notifRepo.DeleteNotification(ctx, notif2.NotificationId, acc1.CommunicationAccountId))

	// Cover NotFound / new-account / filter branches across repositories
	_, err = blockRepo.GetAccountByID(ctx, 999999)
	assert.Error(t, err)
	_, err = blockRepo.GetBlock(ctx, 999999, 888888)
	assert.Error(t, err)
	_, err = blockRepo.GetBlockByID(ctx, 999999)
	assert.Error(t, err)
	assert.Error(t, blockRepo.UnblockUser(ctx, acc1.CommunicationAccountId, 999999))

	_, err = campRepo.GetAccountByUserID(ctx, 999999)
	assert.Error(t, err)
	_, err = campRepo.GetAccountByStaffID(ctx, 999999)
	assert.Error(t, err)
	_, err = campRepo.GetByID(ctx, 999999)
	assert.Error(t, err)
	campusID := int64(1)
	majorID := int64(2)
	specID := int64(3)
	isReadTrue := true
	_, _, _, err = campRepo.ListForStudent(ctx, ports.StudentBroadcastFilter{
		AccountID:        acc1.CommunicationAccountId,
		CampusID:         &campusID,
		MajorID:          &majorID,
		SpecializationID: &specID,
		IsRead:           &isReadTrue,
		PageNumber:       1,
		PageSize:         10,
	})
	assert.NoError(t, err)
	_, err = campRepo.GetDetailForStudent(ctx, 999999, acc1.CommunicationAccountId, &campusID, &majorID, &specID)
	assert.Error(t, err)

	_, err = convRepo.FindDirectConversationBetween(ctx, 999999, 888888)
	assert.Error(t, err)
	_, err = convRepo.GetConversationByID(ctx, 999999)
	assert.Error(t, err)
	_, err = msgRepo.GetMessageByID(ctx, 999999)
	assert.Error(t, err)
	assert.Error(t, msgRepo.SoftDeleteMessage(ctx, 999999, acc1.CommunicationAccountId))

	_, err = notifRepo.GetAccountByUserID(ctx, 999999)
	assert.Error(t, err)
	brandNewNotifAcc, err := notifRepo.GetOrCreateAccountByUserID(ctx, 987654)
	require.NoError(t, err)
	require.NotNil(t, brandNewNotifAcc)
	assert.Error(t, notifRepo.MarkAsRead(ctx, 999999, acc1.CommunicationAccountId))
	assert.Error(t, notifRepo.DeleteNotification(ctx, 999999, acc1.CommunicationAccountId))
}
