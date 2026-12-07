namespace WpfFactory.Sample.Infrastructure.Firebird.Backup;

public sealed class BackupMetadata
{
    public int Version { get; set; } = 1;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public string OperationId { get; set; } = string.Empty;
    public string Server { get; set; } = string.Empty;
    public int Port { get; set; }
    public string DatabaseAlias { get; set; } = string.Empty;
    public string User { get; set; } = string.Empty;
    public string BackupFileName { get; set; } = string.Empty;
    public long BackupSizeBytes { get; set; }
}
