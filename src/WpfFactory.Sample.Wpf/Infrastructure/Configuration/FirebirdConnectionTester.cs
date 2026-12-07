using FirebirdSql.Data.FirebirdClient;
using WpfFactory.Sample.Infrastructure.Firebird.Configuration;

namespace WpfFactory.Sample.Wpf.Infrastructure.Configuration;

public sealed class FirebirdConnectionTester : IConnectionTester
{
    public async Task<ConnectionTestResult> TestAsync(
        DatabaseConnectionSettings settings,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var options = FirebirdConnectionOptionsMapper.ToFirebirdConnectionOptions(settings);
            FirebirdConnectionOptionsValidator.ValidateAndThrow(options);

            var builder = new FbConnectionStringBuilder
            {
                DataSource = options.Host,
                Port = options.Port,
                Database = options.DatabaseAlias,
                UserID = options.User,
                Password = options.Password,
                Charset = options.Charset
            };

            await using var connection = new FbConnection(builder.ToString());
            await connection.OpenAsync(cancellationToken);
            return ConnectionTestResult.Success();
        }
        catch (Exception exception)
        {
            return ConnectionTestResult.Failed(exception.Message);
        }
    }
}
