namespace WpfFactory.Sample.Infrastructure.Firebird.Migrations;

internal interface IFirebirdMigrationScriptProvider
{
    IReadOnlyList<FirebirdMigrationScript> GetScripts();
}
