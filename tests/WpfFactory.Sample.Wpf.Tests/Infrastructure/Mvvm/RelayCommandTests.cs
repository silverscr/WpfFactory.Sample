using WpfFactory.Sample.Wpf.Infrastructure.Mvvm;
using Xunit;

namespace WpfFactory.Sample.Wpf.Tests.Infrastructure.Mvvm;

public sealed class RelayCommandTests
{
    [Fact]
    public void Execute_InvokesAction()
    {
        var executed = false;
        var command = new RelayCommand(() => executed = true);

        command.Execute(null);

        Assert.True(executed);
    }

    [Fact]
    public void CanExecute_UsesPredicate()
    {
        var command = new RelayCommand(() => { }, () => false);

        var canExecute = command.CanExecute(null);

        Assert.False(canExecute);
    }
}
