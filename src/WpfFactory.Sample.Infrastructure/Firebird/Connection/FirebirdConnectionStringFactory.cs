using FirebirdSql.Data.FirebirdClient;
using WpfFactory.Sample.Infrastructure.Firebird.Configuration;

namespace WpfFactory.Sample.Infrastructure.Firebird.Connection;

internal sealed class FirebirdConnectionStringFactory
{
    public string Create(FirebirdConnectionOptions options)
    {
        FirebirdConnectionOptionsValidator.ValidateAndThrow(options);

        var builder = new FbConnectionStringBuilder
        {
            DataSource = options.Host.Trim(),
            Port = options.Port,
            Database = options.DatabaseAlias.Trim(),
            UserID = options.User.Trim(),
            Password = options.Password,
            Charset = options.Charset.Trim()
        };

        return builder.ToString();
    }
}
