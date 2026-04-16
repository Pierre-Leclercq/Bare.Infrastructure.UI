using Bare.Infrastructure.UI.Pickers;

namespace Bare.Infrastructure.UI.Tests;

public sealed class PathPickerRefreshThrottleTests
{
    [Fact]
    public void ShouldRefresh_Force_ReturnsTrue()
    {
        var sut = new PathPickerRefreshThrottle();

        Assert.True(sut.ShouldRefresh(processed: 0, total: -1, force: true));
    }

    [Fact]
    public void ShouldRefresh_DuplicateSnapshot_ReturnsFalse()
    {
        var sut = new PathPickerRefreshThrottle();

        Assert.True(sut.ShouldRefresh(processed: 0, total: -1, force: true));
        Assert.False(sut.ShouldRefresh(processed: 0, total: -1));
    }

    [Fact]
    public void ShouldRefresh_StepBoundary_ReturnsTrue()
    {
        var sut = new PathPickerRefreshThrottle();

        Assert.True(sut.ShouldRefresh(processed: 0, total: -1, force: true));
        Assert.True(sut.ShouldRefresh(processed: PathPickerRefreshThrottle.Step, total: -1));
    }
}
