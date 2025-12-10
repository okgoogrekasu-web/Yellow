using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Yellow.Views;
using Yellow.Services;

namespace Yellow.ViewModels
{
    /// <summary>
    /// メインビューモデル
    /// </summary>
    public partial class MainViewModel : ObservableObject
    {
        private readonly ExcelService _excelService = new();
        private readonly SettingsService _settingsService = new();

        [ObservableProperty]
        private UserControl _currentView = new FileSearchView();

        /// <summary>
        /// ファイル検索ビューに切り替え
        /// </summary>
        [RelayCommand]
        private void ShowFileSearchView()
        {
            CurrentView = new FileSearchView();
        }

        /// <summary>
        /// エクセル操作ビュー（シンプルエクセル表示ウィンドウを開く）
        /// </summary>
        [RelayCommand]
        private void ShowExcelView()
        {
            var simpleExcelViewWindow = new SimpleExcelViewWindow
            {
                Owner = Application.Current.MainWindow
            };

            simpleExcelViewWindow.ShowDialog();
        }


        /// <summary>
        /// アプリケーション終了コマンド
        /// </summary>
        [RelayCommand]
        private void Exit()
        {
            Application.Current.Shutdown();
        }

        /// <summary>
        /// 設定ウィンドウを開くコマンド
        /// </summary>
        [RelayCommand]
        private void OpenSettings()
        {
            var settingsWindow = new SettingsWindow
            {
                Owner = Application.Current.MainWindow
            };

            settingsWindow.ShowDialog();
        }

        /// <summary>
        /// シンプルエクセル表示ウィンドウを開くコマンド
        /// </summary>
        [RelayCommand]
        private void OpenSimpleExcelView()
        {
            var simpleExcelViewWindow = new SimpleExcelViewWindow
            {
                Owner = Application.Current.MainWindow
            };

            simpleExcelViewWindow.ShowDialog();
        }

        /// <summary>
        /// 作業進捗管理ウィンドウを開くコマンド
        /// </summary>
        [RelayCommand]
        private void OpenProgressWindow()
        {
            var progressWindow = new ProgressWindow
            {
                Owner = Application.Current.MainWindow
            };

            progressWindow.ShowDialog();
        }

        /// <summary>
        /// 共有のExcelをローカルキャッシュ（マクロなし .xlsx）へ保存して設定を更新
        /// </summary>
        [RelayCommand]
        private async Task RefreshExcelCacheAsync()
        {
            try
            {
                var settings = _settingsService.LoadSettings();
                if (string.IsNullOrWhiteSpace(settings.ExcelDataPath))
                {
                    MessageBox.Show("設定でExcelファイルのパスを指定してください。", "情報", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var sourcePath = settings.ExcelDataPath;
                if (sourcePath.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                {
                    sourcePath = _excelService.ResolveShortcut(sourcePath);
                }

                if (!File.Exists(sourcePath))
                {
                    MessageBox.Show($"Excelファイルが見つかりません。\n{sourcePath}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var cacheDir = Path.Combine(baseDir, "DataCache");
                Directory.CreateDirectory(cacheDir);
                var cachePath = Path.Combine(cacheDir, "ExcelDataCache.xlsx");

                await Task.Run(() =>
                {
                    using var workbook = _excelService.OpenWorkbook(sourcePath);
                    _excelService.SaveWorkbook(workbook, cachePath);
                });

                // 設定をキャッシュ側に更新
                settings.ExcelDataPath = cachePath;
                _settingsService.SaveSettings(settings);

                MessageBox.Show($"Excelキャッシュを更新しました。\n{cachePath}", "情報", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                var detail = ex.InnerException != null
                    ? $"{ex.Message} / Inner: {ex.InnerException.Message}"
                    : ex.Message;
                MessageBox.Show($"Excelキャッシュの更新に失敗しました。\n原因: {detail}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

