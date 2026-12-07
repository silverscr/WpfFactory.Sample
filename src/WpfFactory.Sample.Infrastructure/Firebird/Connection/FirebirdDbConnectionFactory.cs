using System.Data.Common;
using FirebirdSql.Data.FirebirdClient;
using WpfFactory.Sample.Infrastructure.Firebird.Configuration;

namespace WpfFactory.Sample.Infrastructure.Firebird.Connection;

internal sealed class FirebirdDbConnectionFactory
{
    private readonly FirebirdConnectionStringFactory _connectionStringFactory;

    public FirebirdDbConnectionFactory()
        : this(new FirebirdConnectionStringFactory())
    {
    }

    public FirebirdDbConnectionFactory(FirebirdConnectionStringFactory connectionStringFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionStringFactory);
        _connectionStringFactory = connectionStringFactory;
    }

    public DbConnection Create(FirebirdConnectionOptions options)
    {
        var connectionString = _connectionStringFactory.Create(options);
        return new FbConnection(connectionString);
    }
}
