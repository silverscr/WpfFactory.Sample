namespace WpfFactory.Sample.Infrastructure.Firebird.Backup;

internal interface IToolRunner
{
    Task<ToolRunResult> RunAsync(string fileName, IReadOnlyList<string> arguments, CancellationToken cancellationToken);
}
