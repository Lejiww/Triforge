using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace Triforge.Editor;

/// <summary>The editor's look (Theme.axaml): the launcher's colours, fonts and rounded islands.</summary>
public partial class Theme : Styles
{
    public Theme() => AvaloniaXamlLoader.Load(this);
}
