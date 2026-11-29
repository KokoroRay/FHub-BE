package messaging

import (
	"bufio"
	"context"
	"fmt"
	"os"
	"path/filepath"
	"strings"
	"testing"
	"time"

	"github.com/stretchr/testify/assert"
	"github.com/stretchr/testify/require"
	"gorm.io/driver/postgres"
	"gorm.io/gorm"
	"gorm.io/gorm/logger"
)

func TestIdentityConsumer_ValidationAndPause(t *testing.T) {
	t.Setenv("KAFKA_BOOTSTRAP_SERVERS", "")
	assert.NoError(t, StartIdentityConsumer(context.Background(), nil))

	t.Setenv("KAFKA_BOOTSTRAP_SERVERS", "localhost:9092")
	assert.Error(t, StartIdentityConsumer(context.Background(), nil))

	assert.Error(t, applyIdentity(nil, []byte("bad-json")))
	assert.Error(t, applyIdentity(nil, []byte(`{"version":1,"source":"identity-service","sequence":1}`)))
	assert.NoError(t, applyIdentity(nil, []byte(`{"version":2,"source":"identity-service","sequence":1,"kind":"ignored","schema":"Identity","table":"Users","key":"1"}`)))
	assert.Error(t, applyIdentity(nil, []byte(`{"version":2,"source":"identity-service","sequence":1,"kind":"entity.changed","schema":"Identity","table":"Users","key":"0"}`)))

	ctx, cancel := context.WithCancel(context.Background())
	cancel()
	pause(ctx)
}

func TestIdentityConsumer_PostgresUserAndStaffSync(t *testing.T) {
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
	pwd := env["POSTGRES_PASSWORD"]
	if pwd == "" {
		t.Skip("POSTGRES_PASSWORD not configured")
	}
	user := env["POSTGRES_USER"]
	if user == "" {
		user = "postgres"
	}
	port := env["DB_PORT"]
	if port == "" {
		port = "5432"
	}
	adminDB, err := gorm.Open(postgres.Open(fmt.Sprintf("host=localhost port=%s user=%s password=%s dbname=postgres sslmode=disable", port, user, pwd)), &gorm.Config{Logger: logger.Discard})
	if err != nil {
		t.Skip("Postgres unreachable")
	}
	sqlAdmin, _ := adminDB.DB()
	dbName := fmt.Sprintf("fhub_comm_msg_%d", time.Now().UnixNano())
	require.NoError(t, adminDB.Exec(fmt.Sprintf(`CREATE DATABASE "%s"`, dbName)).Error)
	t.Cleanup(func() {
		_ = adminDB.Exec(fmt.Sprintf(`DROP DATABASE IF EXISTS "%s" WITH (FORCE)`, dbName)).Error
		_ = sqlAdmin.Close()
	})
	db, err := gorm.Open(postgres.Open(fmt.Sprintf("host=localhost port=%s user=%s password=%s dbname=%s sslmode=disable", port, user, pwd, dbName)), &gorm.Config{Logger: logger.Discard})
	require.NoError(t, err)
	sqlTest, _ := db.DB()
	t.Cleanup(func() { _ = sqlTest.Close() })
	initSQL, err := os.ReadFile(filepath.Join(beRoot, "deploy", "init-db.sql"))
	require.NoError(t, err)
	require.NoError(t, db.Exec(string(initSQL)).Error)

	ctx, cancel := context.WithCancel(context.Background())
	t.Setenv("KAFKA_BOOTSTRAP_SERVERS", "127.0.0.1:1")
	require.NoError(t, StartIdentityConsumer(ctx, db))
	cancel()

	// Users seq 10
	evUser := []byte(`{"version":2,"source":"identity-service","sequence":10,"kind":"entity.changed","schema":"Identity","table":"Users","key":"77","deleted":false,"data":{"AccountStatus":"ACTIVE"}}`)
	require.NoError(t, applyIdentity(db, evUser))
	// Duplicate seq 10 -> inbox skips
	require.NoError(t, applyIdentity(db, evUser))
	// Older seq 5 -> version skips
	evOld := []byte(`{"version":2,"source":"identity-service","sequence":5,"kind":"entity.changed","schema":"Identity","table":"Users","key":"77","deleted":true,"data":{"AccountStatus":"SUSPENDED"}}`)
	require.NoError(t, applyIdentity(db, evOld))
	// Staff seq 20 -> StaffId upsert
	evStaff := []byte(`{"version":2,"source":"identity-service","sequence":20,"kind":"entity.changed","schema":"Identity","table":"Staff","key":"3","deleted":false,"data":{"AccountStatus":"ACTIVE"}}`)
	require.NoError(t, applyIdentity(db, evStaff))
}
