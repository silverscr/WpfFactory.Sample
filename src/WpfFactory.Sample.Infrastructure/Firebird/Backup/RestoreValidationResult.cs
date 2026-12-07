namespace WpfFactory.Sample.Infrastructure.Firebird.Backup;

internal sealed record RestoreValidationResult(bool IsSuccess, int SchemaMigrationsCount, string Message);
