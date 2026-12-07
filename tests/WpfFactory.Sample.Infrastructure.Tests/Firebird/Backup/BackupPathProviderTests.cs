using WpfFactory.Sample.Infrastructure.Firebird.Backup;
using Xunit;

namespace WpfFactory.Sample.Infrastructure.Tests.Firebird.Backup;

public sealed class BackupPathProviderTests
{
    [Fact]
    public void BuildBackupFileName_UsesUtcTimestampAndSanitizedAlias()
    {
        var timestamp = new DateTimeOffset(2025, 01, 15, 13, 45, 59, TimeSpan.Zero);

        var fileName = BackupPathProvider.BuildBackupFileName(" My/Alias 01 ", timestamp);

        Assert.Equal("20250115-134559_MY_ALIAS_01_full.fbk", fileName);
    }

    [Fact]
    public void GetDefaultBackupDirectory_UsesLocalAppDataAndSanitizedAlias()
    {
        var directory = BackupPathProvider.GetDefaultBackupDirectory(" sales-db ");

        Assert.EndsWith(Path.Combine("WpfFactory.Sample", "backups", "SALES-DB"), directory, StringComparison.OrdinalIgnoreCase);
    }
}
