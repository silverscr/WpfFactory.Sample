using System.Text;

namespace WpfFactory.Sample.Infrastructure.Firebird.Backup;

public static class BackupPathProvider
{
    public static string GetDefaultBackupDirectory(string databaseAlias)
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var safeAlias = SanitizeAlias(databaseAlias);
        return Path.Combine(localAppData, "WpfFactory.Sample", "backups", safeAlias);
    }

    public static string BuildBackupFileName(string databaseAlias, DateTimeOffset utcNow)
    {
        var safeAlias = SanitizeAlias(databaseAlias);
        return $"{utcNow:yyyyMMdd-HHmmss}_{safeAlias}_full.fbk";
    }

    private static string SanitizeAlias(string databaseAlias)
    {
        if (string.IsNullOrWhiteSpace(databaseAlias))
        {
            return "UNKNOWN";
        }

        var builder = new StringBuilder(databaseAlias.Length);
        foreach (var character in databaseAlias.Trim())
        {
            if (char.IsLetterOrDigit(character) || character is '_' or '-')
            {
                builder.Append(char.ToUpperInvariant(character));
                continue;
            }

            builder.Append('_');
        }

        return builder.ToString();
    }
}
