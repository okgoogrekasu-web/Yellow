using System.Windows.Controls;
using Yellow.ViewModels;

namespace Yellow.Views
{
    /// <summary>
    /// FileCollectionView.xaml の相互作用ロジック
    /// </summary>
    public partial class FileCollectionView : UserControl
    {
        public FileCollectionView()
        {
            InitializeComponent();
            DataContext = new FileCollectionViewModel();
        }
    }
}



