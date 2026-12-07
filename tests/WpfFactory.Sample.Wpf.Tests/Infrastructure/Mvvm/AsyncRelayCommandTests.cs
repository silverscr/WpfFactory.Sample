using WpfFactory.Sample.Wpf.Infrastructure.Mvvm;
using Xunit;

namespace WpfFactory.Sample.Wpf.Tests.Infrastructure.Mvvm;

public sealed class AsyncRelayCommandTests
{
    [Fact]
    public async Task ExecuteAsync_InvokesDelegate()
    {
        var executed = false;
        var command = new AsyncRelayCommand(_ =>
        {
            executed = true;
            return Task.CompletedTask;
        });

        await command.ExecuteAsync(TestContext.Current.CancellationToken);

        Assert.True(executed);
    }

    [Fact]
    public async Task ExecuteAsync_DisablesCommandWhileRunning()
    {
        var started = new TaskCompletionSource<bool>();
        var release = new TaskCompletionSource<bool>();
        var command = new AsyncRelayCommand(async _ =>
        {
            started.SetResult(true);
            await release.Task;
        });

        var execution = command.ExecuteAsync(TestContext.Current.CancellationToken);
        await started.Task;

        Assert.False(command.CanExecute(null));

        release.SetResult(true);
        await execution;

        Assert.True(command.CanExecute(null));
    }

    [Fact]
    public async Task Cancel_CancelsToken()
    {
        var canceled = false;
        var started = new TaskCompletionSource<bool>();
        var command = new AsyncRelayCommand(async token =>
        {
            started.SetResult(true);
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(5), token);
            }
            catch (OperationCanceledException)
            {
                canceled = true;
            }
        });

        var execution = command.ExecuteAsync(TestContext.Current.CancellationToken);
        await started.Task;
        command.Cancel();
        await execution;

        Assert.True(canceled);
    }
}
