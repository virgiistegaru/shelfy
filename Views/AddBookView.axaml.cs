using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Shelfy.Views;

public partial class AddBookView : UserControl
{
    public AddBookView()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
