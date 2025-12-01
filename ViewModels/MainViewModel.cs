using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows;

namespace Yellow.ViewModels
{
    /// <summary>
    /// メインビューモデル
    /// </summary>
    public partial class MainViewModel : ObservableObject
    {
        /// <summary>
        /// アプリケーション終了コマンド
        /// </summary>
        [RelayCommand]
        private void Exit()
        {
            Application.Current.Shutdown();
        }
    }
}

