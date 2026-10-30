"""Integration tests use an isolated, disposable PostgreSQL database only."""
import os
from pathlib import Path
import unittest
import uuid

import psycopg
from psycopg import sql

import worker
from bridge import configure_bridge


@unittest.skipUnless(os.getenv("SYNC_TEST_DSN"), "set SYNC_TEST_DSN to a disposable database")
class SyncTests(unittest.TestCase):
    def setUp(self):
        self.conn = psycopg.connect(os.environ["SYNC_TEST_DSN"], autocommit=True)
        # Refuse any database not explicitly named as a test database.
        if not self.conn.info.dbname.startswith("fhub_sync_test"):
            self.conn.close()
            raise RuntimeError("test database name must start with fhub_sync_test")
        self.addCleanup(self.conn.close)
        for name in ("Sync", "Identity", "Profile", "Governance", "Interaction", "Communication"):
            self.conn.execute(sql.SQL("DROP SCHEMA IF EXISTS {} CASCADE").format(sql.Identifier(name)))
            self.conn.execute(sql.SQL("CREATE SCHEMA {}").format(sql.Identifier(name)))
        self.conn.execute('''
            CREATE TABLE "Identity"."Users" ("UserId" bigint PRIMARY KEY,
                "AccountStatus" text NOT NULL DEFAULT 'ACTIVE', "DeletedAt" timestamp,
                "LastLoginAt" timestamp);
            CREATE TABLE "Identity"."Staff" ("StaffId" bigint PRIMARY KEY,
                "AccountStatus" text NOT NULL DEFAULT 'ACTIVE', "DeletedAt" timestamp);
            CREATE TABLE "Profile"."UserProfiles" ("UserId" bigint UNIQUE,
                "FullName" text NOT NULL, "DeletedAt" timestamp);
            CREATE TABLE "Governance"."GovernanceAccounts" ("StaffId" bigint UNIQUE, "IsActive" bool);
            CREATE TABLE "Interaction"."EngagementAccounts" ("UserId" bigint UNIQUE,
                "IsActive" bool, "ReputationScore" bigint DEFAULT 0);
            CREATE TABLE "Communication"."CommunicationAccounts" ("UserId" bigint UNIQUE,
                "StaffId" bigint UNIQUE, "IsActive" bool, "AllowDirectMessages" bool DEFAULT true);
        ''')
        self.conn.execute(Path(__file__).with_name("target.sql").read_text())

    def install(self):
        with self.conn.transaction():
            self.conn.execute(Path(__file__).with_name("source.sql").read_text())

    def events(self):
        return [dict(payload, event_id=event_id) for event_id, payload in self.conn.execute(
            'SELECT "EventId", "Payload" FROM "Sync"."Outbox" ORDER BY "EventId"')]

    def test_bootstrap_is_idempotent_and_excludes_credentials(self):
        self.conn.execute('INSERT INTO "Identity"."Users" ("UserId") VALUES (1)')
        self.conn.execute('INSERT INTO "Identity"."Staff" ("StaffId") VALUES (2)')
        self.install()
        self.install()
        self.assertEqual(len(self.events()), 2)
        self.assertEqual(set(self.events()[0]), {
            "schema_version", "actor_type", "actor_id", "active", "deleted_at", "event_id"})

    def test_outbox_rolls_back_with_source_write(self):
        self.install()
        with self.assertRaisesRegex(RuntimeError, "rollback"):
            with self.conn.transaction():
                self.conn.execute('INSERT INTO "Identity"."Users" ("UserId") VALUES (1)')
                raise RuntimeError("rollback")
        self.assertEqual(self.events(), [])

    def test_lifecycle_changes_and_hard_delete_are_captured(self):
        self.install()
        self.conn.execute('INSERT INTO "Identity"."Users" ("UserId") VALUES (1)')
        self.conn.execute('UPDATE "Identity"."Users" SET "LastLoginAt" = now()')
        self.assertEqual(len(self.events()), 1)
        self.conn.execute('UPDATE "Identity"."Users" SET "AccountStatus" = \'SUSPENDED\'')
        self.conn.execute('DELETE FROM "Identity"."Users"')
        self.assertEqual([e["active"] for e in self.events()], [True, False, False])
        self.assertIsNotNone(self.events()[-1]["deleted_at"])

    def test_projection_deduplicates_and_ignores_stale_updates(self):
        self.install()
        self.conn.execute('INSERT INTO "Identity"."Users" ("UserId") VALUES (1)')
        self.conn.execute('UPDATE "Identity"."Users" SET "AccountStatus" = \'SUSPENDED\'')
        first, last = self.events()
        worker.apply_projection(self.conn, "target", last)
        worker.apply_projection(self.conn, "target", last)
        worker.apply_projection(self.conn, "target", first)
        self.assertEqual(self.conn.execute(
            'SELECT "IsActive" FROM "Interaction"."EngagementAccounts"').fetchall(), [(False,)])

    def test_destination_failure_rolls_back_version_and_all_projections(self):
        self.install()
        self.conn.execute('INSERT INTO "Identity"."Users" ("UserId") VALUES (1)')
        self.conn.execute('DROP TABLE "Communication"."CommunicationAccounts"')
        with self.assertRaises(psycopg.errors.UndefinedTable):
            worker.apply_projection(self.conn, "target", self.events()[0])
        self.assertEqual(self.conn.execute('SELECT count(*) FROM "Sync"."ProjectionVersions"').fetchone()[0], 0)
        self.assertEqual(self.conn.execute('SELECT count(*) FROM "Interaction"."EngagementAccounts"').fetchone()[0], 0)

    def test_user_and_staff_with_same_id_have_separate_accounts(self):
        self.install()
        self.conn.execute('INSERT INTO "Identity"."Users" ("UserId") VALUES (1)')
        self.conn.execute('INSERT INTO "Identity"."Staff" ("StaffId") VALUES (1)')
        for event in self.events():
            worker.apply_projection(self.conn, "target", event)
        self.assertEqual(self.conn.execute(
            'SELECT count(*) FROM "Communication"."CommunicationAccounts"').fetchone()[0], 2)

    def test_preserves_profile_reputation_and_preferences(self):
        self.install()
        self.conn.execute('INSERT INTO "Identity"."Users" ("UserId") VALUES (1)')
        self.conn.execute('INSERT INTO "Profile"."UserProfiles" VALUES (1, \'Existing Name\', NULL)')
        self.conn.execute('INSERT INTO "Interaction"."EngagementAccounts" VALUES (1, true, 250)')
        self.conn.execute('INSERT INTO "Communication"."CommunicationAccounts" VALUES (1, NULL, true, false)')
        # Separate DB connections have their own version tables in production.
        worker.apply_projection(self.conn, "source", self.events()[0])
        self.conn.execute('TRUNCATE "Sync"."ProjectionVersions"')
        worker.apply_projection(self.conn, "target", self.events()[0])
        self.assertEqual(self.conn.execute('SELECT "FullName" FROM "Profile"."UserProfiles"').fetchone()[0], "Existing Name")
        self.assertEqual(self.conn.execute('SELECT "ReputationScore" FROM "Interaction"."EngagementAccounts"').fetchone()[0], 250)
        self.assertFalse(self.conn.execute('SELECT "AllowDirectMessages" FROM "Communication"."CommunicationAccounts"').fetchone()[0])

    def test_publish_failure_leaves_outbox_pending(self):
        self.install()
        self.conn.execute('INSERT INTO "Identity"."Users" ("UserId") VALUES (1)')

        class Broker:
            error = "unavailable"

            def produce(inner, _topic, **args):
                inner.callback = args["on_delivery"]

            def flush(inner, _timeout):
                inner.callback(inner.error, None)
                return 0

        broker = Broker()
        with self.assertRaises(RuntimeError):
            worker.publish_batch(self.conn, broker)
        self.assertIsNone(self.conn.execute('SELECT "PublishedAt" FROM "Sync"."Outbox"').fetchone()[0])
        broker.error = None
        self.assertEqual(worker.publish_batch(self.conn, broker), 1)
        self.assertIsNotNone(self.conn.execute('SELECT "PublishedAt" FROM "Sync"."Outbox"').fetchone()[0])

    def test_reconciliation_repairs_missing_destination_with_new_version(self):
        self.install()
        self.conn.execute('INSERT INTO "Identity"."Users" ("UserId") VALUES (1)')
        worker.apply_projection(self.conn, "target", self.events()[0])
        self.conn.execute('DELETE FROM "Communication"."CommunicationAccounts"')
        worker.reconcile(self.conn)
        worker.apply_projection(self.conn, "target", self.events()[-1])
        self.assertEqual(self.conn.execute(
            'SELECT count(*) FROM "Communication"."CommunicationAccounts"').fetchone()[0], 1)

    def test_foreign_schema_reads_writes_rollbacks_and_protects_local_tables(self):
        database = "fhub_sync_test_bridge_" + uuid.uuid4().hex
        self.conn.execute(sql.SQL("CREATE DATABASE {}").format(sql.Identifier(database)))
        remote = psycopg.connect(os.environ["SYNC_TEST_DSN"], dbname=database, autocommit=True)
        try:
            remote.execute('''CREATE SCHEMA "BridgeTest";
                CREATE TABLE "BridgeTest"."Items" ("Id" bigint PRIMARY KEY, "Value" text);
                INSERT INTO "BridgeTest"."Items" VALUES (1, 'original')''')
            configure_bridge(self.conn, remote, "fhub_test_bridge", ("BridgeTest",))
            configure_bridge(self.conn, remote, "fhub_test_bridge", ("BridgeTest",))
            self.assertEqual(self.conn.execute('SELECT "Value" FROM "BridgeTest"."Items"').fetchone()[0], "original")
            self.conn.execute('UPDATE "BridgeTest"."Items" SET "Value"=\'changed\' WHERE "Id"=1')
            self.assertEqual(remote.execute('SELECT "Value" FROM "BridgeTest"."Items"').fetchone()[0], "changed")
            with self.assertRaisesRegex(RuntimeError, "rollback"):
                with self.conn.transaction():
                    self.conn.execute('UPDATE "BridgeTest"."Items" SET "Value"=\'rolled-back\' WHERE "Id"=1')
                    raise RuntimeError("rollback")
            self.assertEqual(remote.execute('SELECT "Value" FROM "BridgeTest"."Items"').fetchone()[0], "changed")
            remote.execute('ALTER TABLE "BridgeTest"."Items" ADD COLUMN "NewColumn" bigint DEFAULT 42')
            configure_bridge(self.conn, remote, "fhub_test_bridge", ("BridgeTest",))
            self.assertEqual(self.conn.execute('SELECT "NewColumn" FROM "BridgeTest"."Items"').fetchone()[0], 42)
            remote.execute('CREATE TABLE "BridgeTest"."LocalOnly" ("Id" bigint)')
            self.conn.execute('CREATE TABLE "BridgeTest"."LocalOnly" ("Id" bigint)')
            with self.assertRaisesRegex(RuntimeError, "refusing to replace local tables"):
                configure_bridge(self.conn, remote, "fhub_test_bridge", ("BridgeTest",))
        finally:
            remote.close()
            self.conn.execute('DROP SERVER IF EXISTS fhub_test_bridge CASCADE')
            self.conn.execute('DROP SCHEMA IF EXISTS "BridgeTest" CASCADE')
            self.conn.execute(sql.SQL("DROP DATABASE {} WITH (FORCE)").format(sql.Identifier(database)))


if __name__ == "__main__":
    unittest.main()
