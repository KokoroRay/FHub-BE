CREATE SCHEMA IF NOT EXISTS "Sync";
CREATE TABLE IF NOT EXISTS "Sync"."ProjectionVersions" (
    "ActorType" text NOT NULL,
    "ActorId" bigint NOT NULL,
    "EventId" bigint NOT NULL,
    "AppliedAt" timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY ("ActorType", "ActorId")
);
