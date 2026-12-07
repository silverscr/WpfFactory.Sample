namespace WpfFactory.Sample.Wpf.Infrastructure.Logging;

internal interface ILogClock
{
    DateTimeOffset UtcNow { get; }
}
