using WinGetJet.Presentation.Controls;

namespace WinGetJet.Presentation.Tests.Controls;

public class ViewConvertTests
{
    [Fact]
    public void ToPercentTest()
    {
        Assert.Equal(0, ViewConvert.ToPercent(0));
        Assert.Equal(50, ViewConvert.ToPercent(0.5));
        Assert.Equal(100, ViewConvert.ToPercent(1));
        Assert.Equal(110, ViewConvert.ToPercent(1.1), 1e-6);
    }
}
