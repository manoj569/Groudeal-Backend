START TRANSACTION;
ALTER TABLE instant_orders ADD "PickupCodeHash" character varying(64);

ALTER TABLE instant_orders ADD "PickupCodeVersion" integer NOT NULL DEFAULT 0;

ALTER TABLE instant_orders ADD "PickupExpiresAtUtc" timestamp with time zone;

ALTER TABLE instant_orders ADD "PickupFailedAttempts" integer NOT NULL DEFAULT 0;

ALTER TABLE instant_orders ADD "PickupIssuedAtUtc" timestamp with time zone;

ALTER TABLE instant_orders ADD "PickupLockedUntilUtc" timestamp with time zone;

ALTER TABLE instant_orders ADD "PickupTokenHash" character varying(64);

ALTER TABLE instant_orders ADD "ReadyAtUtc" timestamp with time zone;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261130155328_AddInstantPickupPass', '10.0.14');

COMMIT;
