namespace WpfFactory.Sample.Infrastructure.Firebird.Backup;

public sealed class BackupResult
{
    public bool IsSuccess { get; set; }
    public string Message { get; set; } = string.Empty;
    public string BackupFilePath { get; set; } = string.Empty;
    public string MetadataFilePath { get; set; } = string.Empty;
    public string OperationId { get; set; } = string.Empty;
}
