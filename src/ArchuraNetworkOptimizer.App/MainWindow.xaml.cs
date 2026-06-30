using System.Windows;
using ArchuraNetworkOptimizer.App.ViewModels;

namespace ArchuraNetworkOptimizer.App;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainWindowViewModel();
    }
}
