namespace WpfFactory.Sample.Infrastructure.Firebird.Migrations;

public sealed record FirebirdMigrationRunResult(
    int AppliedCount,
    int SkippedCount,
    IReadOnlyList<string> AppliedMigrationIds,
    IReadOnlyList<string> SkippedMigrationIds);
