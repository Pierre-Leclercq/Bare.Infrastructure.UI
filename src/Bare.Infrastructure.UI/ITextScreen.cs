namespace Bare.Infrastructure.UI;

public interface ITextScreen
{
    bool ShouldClearBeforeRender { get; }
    TextScreenModel Build();
}
