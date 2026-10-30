-- Additive migration. The outbox is committed atomically with Identity changes.
CREATE SCHEMA IF NOT EXISTS "Sync";
CREATE TABLE IF NOT EXISTS "Sync"."Outbox" (
    "EventId" bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    "ActorType" text NOT NULL CHECK ("ActorType" IN ('user', 'staff')),
    "ActorId" bigint NOT NULL,
    "Payload" jsonb NOT NULL,
    "CreatedAt" timestamptz NOT NULL DEFAULT now(),
    "PublishedAt" timestamptz
);
CREATE INDEX IF NOT EXISTS ix_sync_outbox_pending
    ON "Sync"."Outbox" ("EventId") WHERE "PublishedAt" IS NULL;
CREATE TABLE IF NOT EXISTS "Sync"."Migrations" (
    "Name" text PRIMARY KEY,
    "AppliedAt" timestamptz NOT NULL DEFAULT now()
);

CREATE OR REPLACE FUNCTION "Sync"."capture_identity"() RETURNS trigger
LANGUAGE plpgsql AS $$
DECLARE
    actor_type text;
    actor_id bigint;
    row_data jsonb;
    deleted_at timestamp;
    active boolean;
BEGIN
    actor_type := CASE TG_TABLE_NAME WHEN 'Users' THEN 'user' ELSE 'staff' END;
    IF TG_OP = 'DELETE' THEN
        row_data := to_jsonb(OLD);
        deleted_at := CURRENT_TIMESTAMP;
        active := false;
    ELSE
        row_data := to_jsonb(NEW);
        deleted_at := (row_data->>'DeletedAt')::timestamp;
        IF row_data->>'AccountStatus' = 'DELETED' THEN
            deleted_at := COALESCE(deleted_at, CURRENT_TIMESTAMP);
        END IF;
        active := row_data->>'AccountStatus' = 'ACTIVE' AND deleted_at IS NULL;
        IF TG_OP = 'UPDATE' THEN
            IF NEW."AccountStatus" IS NOT DISTINCT FROM OLD."AccountStatus"
               AND NEW."DeletedAt" IS NOT DISTINCT FROM OLD."DeletedAt" THEN
                RETURN NEW;
            END IF;
        END IF;
    END IF;
    actor_id := (row_data->>CASE actor_type WHEN 'user' THEN 'UserId' ELSE 'StaffId' END)::bigint;
    INSERT INTO "Sync"."Outbox" ("ActorType", "ActorId", "Payload")
    VALUES (actor_type, actor_id, jsonb_build_object(
        'schema_version', 1, 'actor_type', actor_type, 'actor_id', actor_id,
        'active', active, 'deleted_at', deleted_at));
    RETURN NULL; -- AFTER trigger: the return value does not change the source row.
END;
$$;

-- SHARE locks make the first snapshot and trigger installation atomic with writes.
LOCK TABLE "Identity"."Users", "Identity"."Staff" IN SHARE ROW EXCLUSIVE MODE;
CREATE OR REPLACE TRIGGER trg_sync_identity_users
    AFTER INSERT OR UPDATE OR DELETE ON "Identity"."Users"
    FOR EACH ROW EXECUTE FUNCTION "Sync"."capture_identity"();
CREATE OR REPLACE TRIGGER trg_sync_identity_staff
    AFTER INSERT OR UPDATE OR DELETE ON "Identity"."Staff"
    FOR EACH ROW EXECUTE FUNCTION "Sync"."capture_identity"();

DO $$
BEGIN
    INSERT INTO "Sync"."Migrations" ("Name") VALUES ('identity-lifecycle-v1')
        ON CONFLICT DO NOTHING;
    IF FOUND THEN
        INSERT INTO "Sync"."Outbox" ("ActorType", "ActorId", "Payload")
        SELECT 'user', "UserId", jsonb_build_object(
            'schema_version', 1, 'actor_type', 'user', 'actor_id', "UserId",
            'active', "AccountStatus" = 'ACTIVE' AND "DeletedAt" IS NULL,
            'deleted_at', CASE WHEN "AccountStatus" = 'DELETED'
                THEN COALESCE("DeletedAt", CURRENT_TIMESTAMP) ELSE "DeletedAt" END)
        FROM "Identity"."Users" ORDER BY "UserId";
        INSERT INTO "Sync"."Outbox" ("ActorType", "ActorId", "Payload")
        SELECT 'staff', "StaffId", jsonb_build_object(
            'schema_version', 1, 'actor_type', 'staff', 'actor_id', "StaffId",
            'active', "AccountStatus" = 'ACTIVE' AND "DeletedAt" IS NULL,
            'deleted_at', CASE WHEN "AccountStatus" = 'DELETED'
                THEN COALESCE("DeletedAt", CURRENT_TIMESTAMP) ELSE "DeletedAt" END)
        FROM "Identity"."Staff" ORDER BY "StaffId";
    END IF;
END;
$$;
