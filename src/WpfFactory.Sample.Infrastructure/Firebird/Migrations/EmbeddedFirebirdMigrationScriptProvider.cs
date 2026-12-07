using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace WpfFactory.Sample.Infrastructure.Firebird.Migrations;

internal sealed class EmbeddedFirebirdMigrationScriptProvider : IFirebirdMigrationScriptProvider
{
    private static readonly Regex MigrationNamePattern = new(@"^\d{4}__.+\.sql$", RegexOptions.Compiled);
    private const string ScriptsNamespaceSegment = ".Firebird.Migrations.Scripts.";

    public IReadOnlyList<FirebirdMigrationScript> GetScripts()
    {
        var assembly = typeof(EmbeddedFirebirdMigrationScriptProvider).Assembly;
        var scripts = new List<FirebirdMigrationScript>();

        foreach (var resourceName in assembly.GetManifestResourceNames())
        {
            var markerIndex = resourceName.IndexOf(ScriptsNamespaceSegment, StringComparison.Ordinal);
            if (markerIndex < 0)
            {
                continue;
            }

            var migrationId = resourceName[(markerIndex + ScriptsNamespaceSegment.Length)..];
            if (!MigrationNamePattern.IsMatch(migrationId))
            {
                continue;
            }

            using var stream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"Migration resource '{resourceName}' was not found.");
            using var reader = new StreamReader(stream, Encoding.UTF8, true);
            var sql = reader.ReadToEnd();
            if (string.IsNullOrWhiteSpace(sql))
            {
                throw new InvalidOperationException($"Migration script '{migrationId}' is empty.");
            }

            scripts.Add(new FirebirdMigrationScript(
                migrationId,
                sql,
                ComputeSha256(sql)));
        }

        scripts.Sort((left, right) => StringComparer.Ordinal.Compare(left.Id, right.Id));

        EnsureNoDuplicates(scripts);
        return scripts;
    }

    private static string ComputeSha256(string content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }

    private static void EnsureNoDuplicates(IReadOnlyCollection<FirebirdMigrationScript> scripts)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var script in scripts)
        {
            if (!ids.Add(script.Id))
            {
                throw new InvalidOperationException($"Duplicate migration id detected: {script.Id}");
            }
        }
    }
}
