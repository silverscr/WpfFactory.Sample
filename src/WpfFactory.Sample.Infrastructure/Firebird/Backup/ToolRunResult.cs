namespace WpfFactory.Sample.Infrastructure.Firebird.Backup;

internal sealed record ToolRunResult(int ExitCode, string StandardOutput, string StandardError);
