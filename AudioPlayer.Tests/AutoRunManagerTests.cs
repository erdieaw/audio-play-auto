using AudioPlayer.Services;

namespace AudioPlayer.Tests;

public class AutoRunManagerTests
{
    [Fact]
    public void EnableAndDisable_DoesNotThrow_AndReturnsState()
    {
        var manager = new AutoRunManager();
        var initialState = manager.IsAutoRunEnabled();

        try
        {
            manager.EnableAutoRun();
            Assert.True(manager.IsAutoRunEnabled());

            manager.DisableAutoRun();
            Assert.False(manager.IsAutoRunEnabled());
        }
        finally
        {
            if (initialState)
            {
                manager.EnableAutoRun();
            }
            else
            {
                manager.DisableAutoRun();
            }
        }
    }
}
