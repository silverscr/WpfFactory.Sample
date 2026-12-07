namespace WpfFactory.Sample.Infrastructure.Firebird.Migrations;

public sealed record FirebirdMigrationScript(
    string Id,
    string Sql,
    string ChecksumSha256);
