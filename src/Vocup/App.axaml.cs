using Avalonia;
using Avalonia.Markup.Xaml;

namespace Vocup;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
#if DEBUG
        this.AttachDeveloperTools();
#endif
    }
}
