namespace WpfFactory.Sample.Infrastructure.Firebird.Backup;

public sealed class RestoreRequest
{
    public string BackupFilePath { get; set; } = string.Empty;
    public string? TargetDatabaseAlias { get; set; }
    public bool ReplaceExistingDatabase { get; set; } = true;
    public string? GbakPath { get; set; }
    public string? OperationId { get; set; }
}
