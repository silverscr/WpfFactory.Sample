namespace WpfFactory.Sample.Infrastructure.Firebird.Backup;

public sealed class BackupRequest
{
    public string? DestinationDirectoryPath { get; set; }
    public string? GbakPath { get; set; }
    public string? OperationId { get; set; }
}
