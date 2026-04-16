namespace Bare.Infrastructure.UI.Tests;

public class PagerTests
{
    [Fact]
    public void Pager_Computes_Page_Metadata()
    {
        var items = Enumerable.Range(0, 45).ToList();
        var sut = new Pager<int>(items, 20);

        Assert.Equal(45, sut.TotalItems);
        Assert.Equal(3, sut.TotalPages);
        Assert.Equal(1, sut.CurrentPage);
    }

    [Fact]
    public void Pager_Navigation_Works()
    {
        var sut = new Pager<int>(Enumerable.Range(0, 5).ToList(), 2);

        Assert.True(sut.Next());
        Assert.True(sut.Next());
        Assert.False(sut.Next());
        Assert.True(sut.Previous());
        Assert.False(sut.GoTo(0));
        Assert.False(sut.GoTo(4));
        Assert.True(sut.GoTo(1));
    }

    [Fact]
    public void Pager_Maps_Selection_To_Source_Index()
    {
        var sut = new Pager<int>(Enumerable.Range(0, 25).ToList(), 10);

        Assert.True(sut.GoTo(2));
        Assert.Equal(10, sut.MapSelectionToIndex(1));
        Assert.Equal(19, sut.MapSelectionToIndex(10));
        Assert.Null(sut.MapSelectionToIndex(11));

        Assert.True(sut.GoTo(3));
        Assert.Equal(24, sut.MapSelectionToIndex(5));
        Assert.Null(sut.MapSelectionToIndex(6));
    }
}
