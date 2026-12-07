namespace WpfFactory.Sample.Wpf.Infrastructure.Configuration;

public interface IEnvironmentVariableReader
{
    string? Get(string name);
}
