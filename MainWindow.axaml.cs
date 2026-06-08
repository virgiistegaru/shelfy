using Avalonia.Controls;
using Shelfy.ViewModels;

namespace Shelfy
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            
            DataContext = new MainWindowViewModel();
        }
    }
}