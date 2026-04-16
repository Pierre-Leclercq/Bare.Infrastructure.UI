namespace Bare.Infrastructure.UI.Tests;

public class InfrastructureUiUnitTests
{
    [Fact]
    public void Identity_Name_Is_Stable()
    {
        Assert.Equal("Bare.Infrastructure.UI", InfrastructureUiIdentity.Name);
    }
}


