using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Yellow.Models;
using Yellow.ViewModels;

namespace Yellow.Views
{
    /// <summary>
    /// FileSearchView.xaml の相互作用ロジック
    /// </summary>
    public partial class FileSearchView : UserControl
    {
        public FileSearchView()
        {
            InitializeComponent();
            DataContext = new FileSearchViewModel();
        }

        private void SearchWordTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && DataContext is FileSearchViewModel viewModel)
            {
                if (viewModel.SearchCommand.CanExecute(null))
                {
                    viewModel.SearchCommand.Execute(null);
                }
            }
        }

        private void DataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is FileSearchViewModel viewModel && viewModel.SelectedItem != null)
            {
                viewModel.OpenItemCommand.Execute(viewModel.SelectedItem);
            }
        }

        private void FoundationDrawingsButton_Click(object sender, RoutedEventArgs e)
        {
            // ファイル収集ウィンドウを表示
            var collectionWindow = new Window
            {
                Title = "基礎図面取得",
                Width = 1000,
                Height = 700,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Window.GetWindow(this),
                Content = new FileCollectionView()
            };

            collectionWindow.ShowDialog();
        }
    }
}

