"""Identity lifecycle -> Profile/Governance and Interaction/Communication.

At-least-once transport, per-actor version guards in each destination transaction.
No credentials, password hashes, tokens or profile contents enter Kafka.
"""
import json
import logging
import os
from pathlib import Path
import signal
import sys
import threading
import time

import psycopg
from confluent_kafka import Consumer, Producer
from psycopg import sql
from bridge import configure_bridge

LOG = logging.getLogger("data-sync")
STOP = threading.Event()
TOPIC = "identity.account-changed.v1"
HEARTBEATS = {"publisher": Path("/tmp/publisher-heartbeat"),
              "consumer": Path("/tmp/consumer-heartbeat")}


def connect(tier):
    prefix = "DB_HIGH_THROUGHPUT" if tier == "source" else "DB_IAM_MASTER"
    return psycopg.connect(
        host=os.environ[prefix + "_HOST"], port=os.getenv(prefix + "_PORT", "5432"),
        dbname=os.getenv(prefix + "_NAME", "postgres"),
        user=os.environ[prefix + "_USER"], password=os.environ[prefix + "_PASSWORD"],
        sslmode=os.getenv(prefix + "_SSLMODE", "disable"),
        connect_timeout=10, application_name="fhub-data-sync",
        options="-c statement_timeout=15000 -c lock_timeout=5000", autocommit=True)


def migrate():
    # Each file is transactional, including its bootstrap marker.
    for tier, files in (("source", ("target.sql", "source.sql")),
                        ("target", ("target.sql",))):
        with connect(tier) as conn:
            with conn.transaction():
                conn.execute("SELECT pg_advisory_xact_lock(73102101)")
                for filename in files:
                    conn.execute(Path(__file__).with_name(filename).read_text())
        LOG.info("migration complete tier=%s", tier)
    with connect("source") as source, connect("target") as target:
        configure_bridge(source, target, "fhub_iam_master", ("Taxonomy", "Content", "Interaction", "Communication"))
        configure_bridge(target, source, "fhub_high_throughput", ("Identity", "Profile", "Governance"))


def validate(event):
    if (event.get("schema_version") != 1 or event.get("actor_type") not in ("user", "staff")
            or type(event.get("actor_id")) is not int or event["actor_id"] <= 0
            or type(event.get("event_id")) is not int or event["event_id"] <= 0
            or type(event.get("active")) is not bool
            or not (event.get("deleted_at") is None or isinstance(event["deleted_at"], str))):
        raise ValueError("unsupported identity event")


def claim_version(conn, event):
    return conn.execute('''
        INSERT INTO "Sync"."ProjectionVersions" ("ActorType", "ActorId", "EventId")
        VALUES (%s, %s, %s)
        ON CONFLICT ("ActorType", "ActorId") DO UPDATE
        SET "EventId" = EXCLUDED."EventId", "AppliedAt" = now()
        WHERE "Sync"."ProjectionVersions"."EventId" < EXCLUDED."EventId"
        RETURNING "EventId"
    ''', (event["actor_type"], event["actor_id"], event["event_id"])).fetchone() is not None


def upsert_account(conn, schema, table, actor_column, event):
    # Update lifecycle only. Preserve reputation, notification preferences and IDs.
    conn.execute(sql.SQL('''
        INSERT INTO {}.{} ({}, "IsActive") VALUES (%s, %s)
        ON CONFLICT ({}) DO UPDATE SET "IsActive" = EXCLUDED."IsActive"
        WHERE {}."IsActive" IS DISTINCT FROM EXCLUDED."IsActive"
    ''').format(sql.Identifier(schema), sql.Identifier(table), sql.Identifier(actor_column),
                sql.Identifier(actor_column), sql.Identifier(table)),
        (event["actor_id"], event["active"]))


def apply_projection(conn, tier, event):
    validate(event)
    with conn.transaction():
        if not claim_version(conn, event):
            return
        if tier == "source":
            if event["actor_type"] == "user":
                # Existing profile fields always win. A placeholder is only for a missing profile.
                conn.execute('''
                    INSERT INTO "Profile"."UserProfiles" ("UserId", "FullName", "DeletedAt")
                    VALUES (%s, %s, %s)
                    ON CONFLICT ("UserId") DO UPDATE SET "DeletedAt" = EXCLUDED."DeletedAt"
                    WHERE "UserProfiles"."DeletedAt" IS DISTINCT FROM EXCLUDED."DeletedAt"
                ''', (event["actor_id"], f'User {event["actor_id"]}', event.get("deleted_at")))
            else:
                upsert_account(conn, "Governance", "GovernanceAccounts", "StaffId", event)
        else:
            if event["actor_type"] == "user":
                upsert_account(conn, "Interaction", "EngagementAccounts", "UserId", event)
            upsert_account(conn, "Communication", "CommunicationAccounts",
                           "UserId" if event["actor_type"] == "user" else "StaffId", event)


def publish_batch(conn, producer):
    rows = conn.execute('''SELECT "EventId", "ActorType", "ActorId", "Payload"
        FROM "Sync"."Outbox" WHERE "PublishedAt" IS NULL ORDER BY "EventId" LIMIT 100''').fetchall()
    if not rows:
        return 0
    delivered, errors = [], []

    def callback(event_id):
        def on_delivery(error, _message):
            if error:
                errors.append(error)
            else:
                delivered.append(event_id)
        return on_delivery

    for event_id, actor_type, actor_id, payload in rows:
        payload["event_id"] = event_id
        producer.produce(TOPIC, key=f"{actor_type}:{actor_id}", value=json.dumps(payload),
                         on_delivery=callback(event_id))
    remaining = producer.flush(30)
    if delivered:
        conn.execute('''UPDATE "Sync"."Outbox" SET "PublishedAt" = now()
            WHERE "EventId" = ANY(%s)''', (delivered,))
    if errors or remaining:
        raise RuntimeError("Kafka delivery not acknowledged; unpublished events will retry")
    LOG.info("published events=%d", len(delivered))
    return len(delivered)


def reconcile(conn):
    # New versions repair projections even if Kafka retention expired or a destination
    # row was removed manually. Credentials and user-owned fields remain excluded.
    with conn.transaction():
        conn.execute('LOCK TABLE "Identity"."Users", "Identity"."Staff" IN SHARE MODE')
        for actor_type, table, key in (("user", "Users", "UserId"), ("staff", "Staff", "StaffId")):
            conn.execute(sql.SQL('''
                INSERT INTO "Sync"."Outbox" ("ActorType", "ActorId", "Payload")
                SELECT %s, {}, jsonb_build_object(
                    'schema_version', 1, 'actor_type', %s::text, 'actor_id', {},
                    'active', "AccountStatus" = 'ACTIVE' AND "DeletedAt" IS NULL,
                    'deleted_at', CASE WHEN "AccountStatus" = 'DELETED'
                        THEN COALESCE("DeletedAt", CURRENT_TIMESTAMP) ELSE "DeletedAt" END)
                FROM "Identity".{} ORDER BY {}
            ''').format(sql.Identifier(key), sql.Identifier(key), sql.Identifier(table), sql.Identifier(key)),
                (actor_type, actor_type))
    LOG.info("identity snapshot queued for reconciliation")


def publisher():
    while not STOP.is_set():
        try:
            with connect("source") as conn:
                # One active publisher preserves ordering across reconnects and deployments.
                if not conn.execute("SELECT pg_try_advisory_lock(73102102)").fetchone()[0]:
                    STOP.wait(5)
                    continue
                producer = Producer({"bootstrap.servers": os.environ["KAFKA_BOOTSTRAP_SERVERS"],
                                     "enable.idempotence": True, "acks": "all",
                                     "delivery.timeout.ms": 25000})
                next_reconcile = time.monotonic() + 3600
                while not STOP.is_set():
                    if time.monotonic() >= next_reconcile:
                        reconcile(conn)
                        next_reconcile = time.monotonic() + 3600
                    count = publish_batch(conn, producer)
                    HEARTBEATS["publisher"].touch()
                    if not count:
                        STOP.wait(1)
        except Exception:
            LOG.exception("publisher failed; retrying from durable outbox")
            STOP.wait(5)


def consumer():
    while not STOP.is_set():
        client = None
        try:
            client = Consumer({"bootstrap.servers": os.environ["KAFKA_BOOTSTRAP_SERVERS"],
                               "group.id": "fhub-account-projections-v1",
                               "auto.offset.reset": "earliest", "enable.auto.commit": False,
                               "enable.auto.offset.store": False})
            client.subscribe([TOPIC])
            with connect("source") as source, connect("target") as target:
                while not STOP.is_set():
                    message = client.poll(1)
                    if message is not None:
                        if message.error():
                            raise RuntimeError(str(message.error()))
                        event = json.loads(message.value())
                        apply_projection(source, "source", event)
                        apply_projection(target, "target", event)
                        # Both DB transactions must commit before advancing Kafka.
                        client.commit(message=message, asynchronous=False)
                        LOG.info("applied event=%s actor=%s:%s", event["event_id"],
                                 event["actor_type"], event["actor_id"])
                    HEARTBEATS["consumer"].touch()
        except Exception:
            # Fail closed on poison messages: log and retry; never silently skip data.
            LOG.exception("consumer failed; uncommitted event will retry")
            STOP.wait(5)
        finally:
            if client is not None:
                client.close()


def health():
    return all(path.exists() and time.time() - path.stat().st_mtime < 90
               for path in HEARTBEATS.values())


def main():
    logging.basicConfig(level=logging.INFO, format="%(asctime)s %(levelname)s %(message)s")
    if len(sys.argv) > 1:
        if sys.argv[1] == "migrate":
            migrate()
            return
        if sys.argv[1] == "health":
            sys.exit(0 if health() else 1)
        if sys.argv[1] == "reconcile":
            with connect("source") as conn:
                reconcile(conn)
            return
        raise ValueError("unknown command")
    for sig in (signal.SIGTERM, signal.SIGINT):
        signal.signal(sig, lambda *_: STOP.set())
    threads = [threading.Thread(target=fn, name=fn.__name__) for fn in (publisher, consumer)]
    for thread in threads:
        thread.start()
    for thread in threads:
        thread.join()


if __name__ == "__main__":
    main()
