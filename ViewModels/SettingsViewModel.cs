using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using System;
using System.IO;
using System.Windows;
using Yellow.Models;
using Yellow.Services;

namespace Yellow.ViewModels
{
    /// <summary>
    /// 設定ビューモデル
    /// </summary>
    public partial class SettingsViewModel : ObservableObject
    {
        private readonly SettingsService _settingsService;

        [ObservableProperty]
        private string _searchPath = string.Empty;

        [ObservableProperty]
        private string _foundationDrawingsSavePath = string.Empty;

        [ObservableProperty]
        private string _excelDataPath = string.Empty;

        public SettingsViewModel()
        {
            _settingsService = new SettingsService();
            LoadSettings();
        }

        /// <summary>
        /// 設定を読み込む
        /// </summary>
        private void LoadSettings()
        {
            var settings = _settingsService.LoadSettings();
            SearchPath = settings.SearchPath;
            
            // 保管先が空の場合はデスクトップをデフォルトに設定
            if (string.IsNullOrWhiteSpace(settings.FoundationDrawingsSavePath))
            {
                FoundationDrawingsSavePath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            }
            else
            {
                FoundationDrawingsSavePath = settings.FoundationDrawingsSavePath;
            }

            ExcelDataPath = settings.ExcelDataPath ?? string.Empty;
        }

        /// <summary>
        /// 検索パス選択コマンド
        /// </summary>
        [RelayCommand]
        private void SelectSearchPath()
        {
            var dialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "検索対象のフォルダを選択してください",
                ShowNewFolderButton = true
            };

            if (!string.IsNullOrEmpty(SearchPath) && Directory.Exists(SearchPath))
            {
                dialog.SelectedPath = SearchPath;
            }

            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                SearchPath = dialog.SelectedPath;
            }
        }

        /// <summary>
        /// 保管先パス選択コマンド
        /// </summary>
        [RelayCommand]
        private void SelectSavePath()
        {
            var dialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "基礎図面の保管先フォルダを選択してください",
                ShowNewFolderButton = true
            };

            if (!string.IsNullOrEmpty(FoundationDrawingsSavePath) && Directory.Exists(FoundationDrawingsSavePath))
            {
                dialog.SelectedPath = FoundationDrawingsSavePath;
            }

            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                FoundationDrawingsSavePath = dialog.SelectedPath;
            }
        }

        /// <summary>
        /// エクセルデータパス選択コマンド
        /// </summary>
        [RelayCommand]
        private void SelectExcelDataPath()
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Excel Files (*.xlsx;*.xlsm;*.xls)|*.xlsx;*.xlsm;*.xls|ショートカット (*.lnk)|*.lnk|All Files (*.*)|*.*",
                Title = "エクセルデータファイルを選択"
            };

            if (!string.IsNullOrEmpty(ExcelDataPath) && System.IO.File.Exists(ExcelDataPath))
            {
                dialog.FileName = ExcelDataPath;
            }

            if (dialog.ShowDialog() == true)
            {
                ExcelDataPath = dialog.FileName;
            }
        }

        /// <summary>
        /// 保存コマンド
        /// </summary>
        [RelayCommand]
        private void Save(Window? window)
        {
            try
            {
                // 保管先ディレクトリが存在しない場合は作成
                if (!string.IsNullOrWhiteSpace(FoundationDrawingsSavePath))
                {
                    if (!Directory.Exists(FoundationDrawingsSavePath))
                    {
                        Directory.CreateDirectory(FoundationDrawingsSavePath);
                    }
                }

                var settings = new AppSettings
                {
                    SearchPath = SearchPath,
                    FoundationDrawingsSavePath = FoundationDrawingsSavePath,
                    ExcelDataPath = ExcelDataPath
                };

                _settingsService.SaveSettings(settings);
                MessageBox.Show("設定を保存しました。", "情報", MessageBoxButton.OK, MessageBoxImage.Information);
                window?.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"設定の保存に失敗しました。\n{ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// キャンセルコマンド
        /// </summary>
        [RelayCommand]
        private void Cancel(Window? window)
        {
            // 設定を再読み込みして変更を破棄
            LoadSettings();
            window?.Close();
        }
    }
}

