namespace WpfFactory.Sample.Infrastructure.Firebird.Backup;

public sealed class RestoreResult
{
    public bool IsSuccess { get; set; }
    public string Message { get; set; } = string.Empty;
    public string OperationId { get; set; } = string.Empty;
    public int SchemaMigrationsCount { get; set; }
}
