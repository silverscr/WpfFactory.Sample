namespace WpfFactory.Sample.Infrastructure.Firebird.Backup;

internal interface IRestoreValidationProbe
{
    Task<RestoreValidationResult> ValidateAsync(string databaseAlias, CancellationToken cancellationToken);
}
