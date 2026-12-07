namespace WpfFactory.Sample.Infrastructure.Firebird.Customers;

internal static class CustomerSchemaSql
{
    public const string EnsureCustomerTable = """
        EXECUTE BLOCK AS
        BEGIN
            IF (NOT EXISTS(
                SELECT 1
                FROM RDB$RELATIONS
                WHERE RDB$RELATION_NAME = 'CUSTOMER'
                  AND COALESCE(RDB$SYSTEM_FLAG, 0) = 0
            )) THEN
            BEGIN
                EXECUTE STATEMENT '
                    CREATE TABLE CUSTOMER (
                        ID CHAR(16) CHARACTER SET OCTETS NOT NULL,
                        VERSION BIGINT NOT NULL,
                        NAME VARCHAR(200) CHARACTER SET UTF8 NOT NULL,
                        TAX_ID VARCHAR(50) CHARACTER SET UTF8,
                        EMAIL VARCHAR(320) CHARACTER SET UTF8,
                        PHONE VARCHAR(50) CHARACTER SET UTF8,
                        CONSTRAINT PK_CUSTOMER PRIMARY KEY (ID),
                        CONSTRAINT CK_CUSTOMER_VERSION_POSITIVE CHECK (VERSION >= 1)
                    )';
            END

            IF (NOT EXISTS(
                SELECT 1
                FROM RDB$INDICES
                WHERE RDB$INDEX_NAME = 'UX_CUSTOMER_TAX_ID'
            )) THEN
            BEGIN
                EXECUTE STATEMENT 'CREATE UNIQUE INDEX UX_CUSTOMER_TAX_ID ON CUSTOMER (TAX_ID)';
            END

            IF (NOT EXISTS(
                SELECT 1
                FROM RDB$INDICES
                WHERE RDB$INDEX_NAME = 'IX_CUSTOMER_NAME'
            )) THEN
            BEGIN
                EXECUTE STATEMENT 'CREATE INDEX IX_CUSTOMER_NAME ON CUSTOMER (NAME)';
            END
        END
        """;
}
