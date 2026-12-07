namespace WpfFactory.Sample.Wpf.Infrastructure.Configuration;

public sealed class ProcessEnvironmentVariableReader : IEnvironmentVariableReader
{
    public string? Get(string name)
    {
        return Environment.GetEnvironmentVariable(name);
    }
}
