using System.Windows;
using Yellow.ViewModels;

namespace Yellow.Views
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            // メニューのコマンド用にMainViewModelを設定
            DataContext = new MainViewModel();
        }
    }
}

