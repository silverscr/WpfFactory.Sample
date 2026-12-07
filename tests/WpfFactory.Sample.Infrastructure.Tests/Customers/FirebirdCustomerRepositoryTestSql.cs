namespace WpfFactory.Sample.Infrastructure.Tests.Customers;

internal static class FirebirdCustomerRepositoryTestSql
{
    public const string DeleteByNamePrefix = """
        DELETE FROM CUSTOMER
        WHERE NAME STARTING WITH @PREFIX
        """;

    public const string InsertSeedCustomer = """
        INSERT INTO CUSTOMER (ID, VERSION, NAME, TAX_ID, EMAIL, PHONE)
        VALUES (
            CAST(@ID AS CHAR(16) CHARACTER SET OCTETS),
            @VERSION,
            @NAME,
            @TAX_ID,
            @EMAIL,
            @PHONE
        )
        """;

    public const string SelectVersionAndNameById = """
        SELECT VERSION, NAME, TAX_ID, EMAIL, PHONE
        FROM CUSTOMER
        WHERE ID = CAST(@ID AS CHAR(16) CHARACTER SET OCTETS)
        """;

    public const string CustomerCountById = """
        SELECT COUNT(*)
        FROM CUSTOMER
        WHERE ID = CAST(@ID AS CHAR(16) CHARACTER SET OCTETS)
        """;
}
