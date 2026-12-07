using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace WpfFactory.Sample.Wpf.Infrastructure.Configuration;

public sealed class DpapiCredentialsStore : ICredentialsStore
{
    private readonly string _credentialsFilePath;

    public DpapiCredentialsStore(string credentialsFilePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(credentialsFilePath);
        _credentialsFilePath = credentialsFilePath;
    }

    public async Task<string?> LoadPasswordAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_credentialsFilePath))
        {
            return null;
        }

        var protectedBytes = await File.ReadAllBytesAsync(_credentialsFilePath, cancellationToken);
        if (protectedBytes.Length == 0)
        {
            return null;
        }

        var plainBytes = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser);
        return Encoding.UTF8.GetString(plainBytes);
    }

    public async Task SavePasswordAsync(string password, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        var directoryPath = Path.GetDirectoryName(_credentialsFilePath)
            ?? throw new InvalidOperationException("Credentials path does not contain a directory.");

        Directory.CreateDirectory(directoryPath);
        var plainBytes = Encoding.UTF8.GetBytes(password);
        var protectedBytes = ProtectedData.Protect(plainBytes, null, DataProtectionScope.CurrentUser);
        var tempFilePath = $"{_credentialsFilePath}.tmp";

        await File.WriteAllBytesAsync(tempFilePath, protectedBytes, cancellationToken);
        if (File.Exists(_credentialsFilePath))
        {
            File.Delete(_credentialsFilePath);
        }

        File.Move(tempFilePath, _credentialsFilePath);
    }
}
