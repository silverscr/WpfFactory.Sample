namespace WpfFactory.Sample.Infrastructure.Firebird.Migrations;

internal static class FirebirdMigrationSql
{
    public const string EnsureSchemaMigrationsTable = """
        EXECUTE BLOCK AS
        BEGIN
            IF (NOT EXISTS(
                SELECT 1
                FROM RDB$RELATIONS
                WHERE RDB$RELATION_NAME = 'SCHEMA_MIGRATIONS'
                  AND COALESCE(RDB$SYSTEM_FLAG, 0) = 0
            )) THEN
            BEGIN
                EXECUTE STATEMENT '
                    CREATE TABLE SCHEMA_MIGRATIONS (
                        MIGRATION_ID VARCHAR(100) CHARACTER SET UTF8 NOT NULL,
                        CHECKSUM_SHA256 CHAR(64) CHARACTER SET ASCII NOT NULL,
                        APPLIED_AT_UTC TIMESTAMP NOT NULL,
                        EXECUTION_MS INTEGER NOT NULL,
                        APPLIED_BY VARCHAR(63) CHARACTER SET UTF8 NOT NULL,
                        CONSTRAINT PK_SCHEMA_MIGRATIONS PRIMARY KEY (MIGRATION_ID)
                    )';
            END
        END
        """;

    public const string EnsureSchemaLockTable = """
        EXECUTE BLOCK AS
        BEGIN
            IF (NOT EXISTS(
                SELECT 1
                FROM RDB$RELATIONS
                WHERE RDB$RELATION_NAME = 'SCHEMA_LOCK'
                  AND COALESCE(RDB$SYSTEM_FLAG, 0) = 0
            )) THEN
            BEGIN
                EXECUTE STATEMENT '
                    CREATE TABLE SCHEMA_LOCK (
                        LOCK_NAME VARCHAR(100) CHARACTER SET UTF8 NOT NULL,
                        OWNER VARCHAR(63) CHARACTER SET UTF8,
                        ACQUIRED_AT_UTC TIMESTAMP,
                        CONSTRAINT PK_SCHEMA_LOCK PRIMARY KEY (LOCK_NAME)
                    )';
            END
        END
        """;

    public const string EnsureMigrationsLockRow = """
        EXECUTE BLOCK AS
        BEGIN
            IF (NOT EXISTS(
                SELECT 1
                FROM SCHEMA_LOCK
                WHERE LOCK_NAME = 'MIGRATIONS'
            )) THEN
            BEGIN
                INSERT INTO SCHEMA_LOCK (LOCK_NAME, OWNER, ACQUIRED_AT_UTC)
                VALUES ('MIGRATIONS', NULL, NULL);
            END
        END
        """;

    public const string SelectAppliedMigrations = """
        SELECT MIGRATION_ID, CHECKSUM_SHA256
        FROM SCHEMA_MIGRATIONS
        ORDER BY MIGRATION_ID
        """;

    public const string InsertAppliedMigration = """
        INSERT INTO SCHEMA_MIGRATIONS (
            MIGRATION_ID,
            CHECKSUM_SHA256,
            APPLIED_AT_UTC,
            EXECUTION_MS,
            APPLIED_BY
        ) VALUES (
            @MIGRATION_ID,
            @CHECKSUM_SHA256,
            CURRENT_TIMESTAMP,
            @EXECUTION_MS,
            CURRENT_USER
        )
        """;
}
