using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Yellow.Models;
using Yellow.Services;

namespace Yellow.ViewModels
{
    /// <summary>
    /// ファイル検索ビューモデル
    /// </summary>
    public partial class FileSearchViewModel : ObservableObject
    {
        private readonly FileSearchService _fileSearchService;
        private readonly SettingsService _settingsService;
        private CancellationTokenSource? _cancellationTokenSource;

        // ナビゲーション履歴
        private readonly Stack<string> _backHistory = new();
        private readonly Stack<string> _forwardHistory = new();
        private string _currentPath = string.Empty;

        [ObservableProperty]
        private string _searchPath = string.Empty;

        [ObservableProperty]
        private string _currentDirectory = string.Empty;

        [ObservableProperty]
        private string _searchWord = string.Empty;

        [ObservableProperty]
        private ObservableCollection<FileSearchItem> _searchResults = new();

        [ObservableProperty]
        private bool _isSearching;

        [ObservableProperty]
        private int _searchProgress;

        [ObservableProperty]
        private string _statusMessage = "準備完了";

        [ObservableProperty]
        private FileSearchItem? _selectedItem;

        [ObservableProperty]
        private bool _canGoBack;

        [ObservableProperty]
        private bool _canGoForward;

        public FileSearchViewModel()
        {
            _fileSearchService = new FileSearchService();
            _settingsService = new SettingsService();

            // 設定を読み込む
            LoadSettings();
        }


        /// <summary>
        /// 検索実行コマンド（再帰検索）
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanSearch))]
        private async Task SearchAsync()
        {
            if (string.IsNullOrWhiteSpace(SearchPath) || !Directory.Exists(SearchPath))
            {
                MessageBox.Show("有効な検索パスを指定してください。", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // 前の検索をキャンセル
            _cancellationTokenSource?.Cancel();
            _cancellationTokenSource = new CancellationTokenSource();

            IsSearching = true;
            SearchResults.Clear();
            StatusMessage = "検索中...";
            SearchProgress = 0;

            try
            {
                var progress = new Progress<int>(value => SearchProgress = value);

                var results = await _fileSearchService.SearchFilesAsync(
                    SearchPath,
                    SearchWord,
                    recursive: true,
                    progress,
                    _cancellationTokenSource.Token);

                SearchResults = new ObservableCollection<FileSearchItem>(results);
                StatusMessage = $"検索完了: {results.Count}件見つかりました";
            }
            catch (OperationCanceledException)
            {
                StatusMessage = "検索がキャンセルされました";
            }
            catch (Exception ex)
            {
                StatusMessage = $"検索エラー: {ex.Message}";
                MessageBox.Show($"検索中にエラーが発生しました。\n{ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsSearching = false;
                SearchProgress = 0;
            }
        }

        /// <summary>
        /// ディレクトリを開く
        /// </summary>
        [RelayCommand]
        private void OpenItem(FileSearchItem? item)
        {
            if (item == null) return;

            if (item.IsDirectory)
            {
                // ディレクトリを開く
                NavigateToDirectory(item.FullPath);
            }
            else
            {
                // ファイルを開く
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = item.FullPath,
                        UseShellExecute = true
                    });
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"ファイルを開けませんでした。\n{ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        /// <summary>
        /// ディレクトリに移動
        /// </summary>
        private void NavigateToDirectory(string directoryPath)
        {
            if (!Directory.Exists(directoryPath))
            {
                MessageBox.Show("ディレクトリが存在しません。", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // 選択したパスより上には移動できない
            if (!IsPathWithinSearchPath(directoryPath))
            {
                MessageBox.Show("選択したパスより上の階層には移動できません。", "情報", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // 現在のパスを履歴に追加（戻る用）
            if (!string.IsNullOrEmpty(_currentPath) && _currentPath != directoryPath)
            {
                _backHistory.Push(_currentPath);
                _forwardHistory.Clear(); // 進む履歴をクリア
            }

            _currentPath = directoryPath;
            CurrentDirectory = directoryPath;

            // ディレクトリの中身を表示
            LoadDirectoryContents(directoryPath);
            
            UpdateNavigationButtons();
        }

        /// <summary>
        /// ディレクトリの中身を読み込む
        /// </summary>
        private void LoadDirectoryContents(string directoryPath)
        {
            try
            {
                var results = _fileSearchService.GetDirectoryContents(directoryPath, SearchWord);
                SearchResults = new ObservableCollection<FileSearchItem>(results);
                StatusMessage = $"{results.Count}件表示中: {directoryPath}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"エラー: {ex.Message}";
                MessageBox.Show($"ディレクトリの読み込みに失敗しました。\n{ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 戻るコマンド
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanGoBackExecute))]
        private void GoBack()
        {
            if (_backHistory.Count == 0) return;

            var previousPath = _backHistory.Pop();
            _forwardHistory.Push(_currentPath);
            _currentPath = previousPath;
            CurrentDirectory = previousPath;

            LoadDirectoryContents(previousPath);
            UpdateNavigationButtons();
        }

        /// <summary>
        /// 進むコマンド
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanGoForwardExecute))]
        private void GoForward()
        {
            if (_forwardHistory.Count == 0) return;

            var nextPath = _forwardHistory.Pop();
            _backHistory.Push(_currentPath);
            _currentPath = nextPath;
            CurrentDirectory = nextPath;

            LoadDirectoryContents(nextPath);
            UpdateNavigationButtons();
        }

        /// <summary>
        /// 上へ移動コマンド（親ディレクトリへ）
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanGoUpExecute))]
        private void GoUp()
        {
            if (string.IsNullOrEmpty(CurrentDirectory)) return;

            try
            {
                var parentDir = Directory.GetParent(CurrentDirectory);
                if (parentDir != null && Directory.Exists(parentDir.FullName))
                {
                    // 選択したパスより上には移動できない
                    if (IsPathWithinSearchPath(parentDir.FullName))
                    {
                        NavigateToDirectory(parentDir.FullName);
                    }
                    else
                    {
                        MessageBox.Show("選択したパスより上の階層には移動できません。", "情報", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"親ディレクトリに移動できませんでした。\n{ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 指定されたパスが検索パス内かどうかを確認
        /// </summary>
        private bool IsPathWithinSearchPath(string path)
        {
            if (string.IsNullOrEmpty(SearchPath) || string.IsNullOrEmpty(path))
                return false;

            try
            {
                var searchPathNormalized = Path.GetFullPath(SearchPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                var targetPathNormalized = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

                return targetPathNormalized.StartsWith(searchPathNormalized, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 戻るが実行可能かどうか
        /// </summary>
        private bool CanGoBackExecute()
        {
            return _backHistory.Count > 0 && !IsSearching;
        }

        /// <summary>
        /// 進むが実行可能かどうか
        /// </summary>
        private bool CanGoForwardExecute()
        {
            return _forwardHistory.Count > 0 && !IsSearching;
        }

        /// <summary>
        /// 上へ移動が実行可能かどうか
        /// </summary>
        private bool CanGoUpExecute()
        {
            if (string.IsNullOrEmpty(CurrentDirectory) || 
                !Directory.Exists(CurrentDirectory) || 
                IsSearching)
            {
                return false;
            }

            var parentDir = Directory.GetParent(CurrentDirectory);
            if (parentDir == null)
            {
                return false;
            }

            // 選択したパスより上には移動できない
            return IsPathWithinSearchPath(parentDir.FullName);
        }

        /// <summary>
        /// ナビゲーションボタンの状態を更新
        /// </summary>
        private void UpdateNavigationButtons()
        {
            CanGoBack = _backHistory.Count > 0;
            CanGoForward = _forwardHistory.Count > 0;
            GoBackCommand.NotifyCanExecuteChanged();
            GoForwardCommand.NotifyCanExecuteChanged();
            GoUpCommand.NotifyCanExecuteChanged();
        }

        /// <summary>
        /// 検索が実行可能かどうか
        /// </summary>
        private bool CanSearch()
        {
            return !IsSearching && !string.IsNullOrWhiteSpace(SearchPath) && System.IO.Directory.Exists(SearchPath);
        }

        /// <summary>
        /// 設定を読み込む
        /// </summary>
        private void LoadSettings()
        {
            var settings = _settingsService.LoadSettings();
            if (!string.IsNullOrEmpty(settings.SearchPath) && Directory.Exists(settings.SearchPath))
            {
                SearchPath = settings.SearchPath;
                CurrentDirectory = settings.SearchPath;
                _currentPath = settings.SearchPath;
                
                // ディレクトリの中身を表示
                LoadDirectoryContents(settings.SearchPath);
            }
        }

        /// <summary>
        /// 設定を保存する
        /// </summary>
        private void SaveSettings()
        {
            var settings = new AppSettings
            {
                SearchPath = SearchPath
            };
            _settingsService.SaveSettings(settings);
        }

        /// <summary>
        /// プロパティ変更時にコマンドの実行可能性を更新
        /// </summary>
        partial void OnSearchPathChanged(string value)
        {
            SearchCommand.NotifyCanExecuteChanged();
        }

        partial void OnIsSearchingChanged(bool value)
        {
            SearchCommand.NotifyCanExecuteChanged();
            UpdateNavigationButtons();
        }

        partial void OnCurrentDirectoryChanged(string value)
        {
            GoUpCommand.NotifyCanExecuteChanged();
        }
    }
}

