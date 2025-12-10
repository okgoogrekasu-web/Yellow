using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Yellow.Models;
using Yellow.Services;

namespace Yellow.ViewModels
{
    /// <summary>
    /// ファイル収集ビューモデル
    /// </summary>
    public partial class FileCollectionViewModel : ObservableObject
    {
        private readonly FileCollectionService _fileCollectionService;
        private readonly SettingsService _settingsService;
        private CancellationTokenSource? _cancellationTokenSource;

        [ObservableProperty]
        private ObservableCollection<FileSearchItem> _collectedFiles = new();

        [ObservableProperty]
        private bool _isCollecting;

        [ObservableProperty]
        private int _collectionProgress;

        [ObservableProperty]
        private string _statusMessage = "準備完了";

        [ObservableProperty]
        private FileSearchItem? _selectedItem;

        public FileCollectionViewModel()
        {
            _fileCollectionService = new FileCollectionService();
            _settingsService = new SettingsService();
        }

        /// <summary>
        /// 基礎図面取得コマンド
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanCollect))]
        private async Task CollectFoundationDrawingsAsync()
        {
            // ディレクトリ選択ダイアログを表示
            var dialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "基礎図面を収集するディレクトリを選択してください",
                ShowNewFolderButton = false
            };

            if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
            {
                return;
            }

            var selectedDirectory = dialog.SelectedPath;

            if (string.IsNullOrWhiteSpace(selectedDirectory) || !System.IO.Directory.Exists(selectedDirectory))
            {
                MessageBox.Show("有効なディレクトリを選択してください。", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // 前の収集をキャンセル
            _cancellationTokenSource?.Cancel();
            _cancellationTokenSource = new CancellationTokenSource();

            IsCollecting = true;
            CollectedFiles.Clear();
            StatusMessage = "収集中...";
            CollectionProgress = 0;

            try
            {
                var progress = new Progress<int>(value => CollectionProgress = value);

                var results = await _fileCollectionService.CollectFoundationDrawingsAsync(
                    selectedDirectory,
                    progress,
                    _cancellationTokenSource.Token);

                CollectedFiles = new ObservableCollection<FileSearchItem>(results);
                StatusMessage = $"収集完了: {results.Count}件の基礎図面ファイルが見つかりました";

                // ファイルを保管先にコピー
                if (results.Count > 0)
                {
                    await CopyFilesToSavePathAsync(results, selectedDirectory);
                }
            }
            catch (OperationCanceledException)
            {
                StatusMessage = "収集がキャンセルされました";
            }
            catch (Exception ex)
            {
                StatusMessage = $"収集エラー: {ex.Message}";
                MessageBox.Show($"ファイル収集中にエラーが発生しました。\n{ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsCollecting = false;
                CollectionProgress = 0;
            }
        }

        /// <summary>
        /// 収集したファイル名からディレクトリ名を生成
        /// 収集したファイル名の最初の8文字または9文字を使用してディレクトリ名を生成
        /// 例: 1A0101K1A01.dwg → 1A0101K1（8文字）、1A0101K10A01.dwg → 1A0101K10（9文字）
        /// K#またはH#の桁数に応じて8文字または9文字を抽出
        /// さらに、MM-dd形式の日付を先頭に付ける
        /// </summary>
        private string GenerateDirectoryNameFromFiles(List<FileSearchItem> files)
        {
            if (files == null || files.Count == 0)
            {
                throw new ArgumentException("ファイルが指定されていません", nameof(files));
            }

            // 最初のファイル名を取得
            var firstFile = files[0];
            if (string.IsNullOrWhiteSpace(firstFile.Name))
            {
                throw new ArgumentException("ファイル名が空です", nameof(files));
            }

            // ファイル名から拡張子を除去
            var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(firstFile.Name);
            
            if (string.IsNullOrWhiteSpace(fileNameWithoutExtension))
            {
                throw new ArgumentException("ファイル名が無効です", nameof(files));
            }

            // ファイル名のパターンを解析（#A####K##または#A####H##）
            // 正規表現でマッチさせて、K#またはH#の桁数を判定
            var pattern = @"^(\dA\d{4})([KH])(\d{1,2})";
            var match = System.Text.RegularExpressions.Regex.Match(fileNameWithoutExtension, pattern);
            
            if (!match.Success)
            {
                throw new ArgumentException($"ファイル名が期待されるパターンに一致しません: {fileNameWithoutExtension}", nameof(files));
            }

            // K#またはH#の部分の桁数を判定
            var kOrHPart = match.Groups[2].Value; // KまたはH
            var numberPart = match.Groups[3].Value; // 数字部分
            
            // 抽出する文字数を決定（K#またはH#が1桁の場合は8文字、2桁の場合は9文字）
            int extractLength = numberPart.Length == 1 ? 8 : 9;
            
            if (fileNameWithoutExtension.Length < extractLength)
            {
                throw new ArgumentException($"ファイル名が{extractLength}文字未満です: {fileNameWithoutExtension}", nameof(files));
            }

            var directoryName = fileNameWithoutExtension.Substring(0, extractLength);
            
            // 現在の日付をMM-dd形式で取得
            var datePrefix = DateTime.Now.ToString("MM-dd");
            
            // MM-dd + " " + ディレクトリ名の形式で返す
            return $"{datePrefix} {directoryName}";
        }

        /// <summary>
        /// 収集したファイルを保管先にコピー
        /// </summary>
        private async Task CopyFilesToSavePathAsync(List<FileSearchItem> files, string sourceDirectoryPath)
        {
            try
            {
                var settings = _settingsService.LoadSettings();
                var savePath = settings.FoundationDrawingsSavePath;

                // 保管先が設定されていない場合はデスクトップを使用
                if (string.IsNullOrWhiteSpace(savePath))
                {
                    savePath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                }

                // 収集したファイル名からディレクトリ名を生成
                string directoryName;
                try
                {
                    directoryName = GenerateDirectoryNameFromFiles(files);
                }
                catch (ArgumentException ex)
                {
                    StatusMessage = $"ディレクトリ名の生成に失敗しました: {ex.Message}";
                    MessageBox.Show($"ディレクトリ名の生成に失敗しました。\n{ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 生成したディレクトリ名でフォルダを作成
                var targetDirectory = Path.Combine(savePath, directoryName);
                if (!Directory.Exists(targetDirectory))
                {
                    Directory.CreateDirectory(targetDirectory);
                }

                // Vanillaサブフォルダを作成
                var vanillaFolder = Path.Combine(targetDirectory, "Vanilla");
                if (!Directory.Exists(vanillaFolder))
                {
                    Directory.CreateDirectory(vanillaFolder);
                }

                StatusMessage = "ファイルをコピー中...";
                var progress = new Progress<int>(value => CollectionProgress = value);

                var successCount = await _fileCollectionService.CopyFilesAsync(
                    files,
                    vanillaFolder,
                    progress,
                    _cancellationTokenSource?.Token ?? CancellationToken.None);

                StatusMessage = $"収集完了: {files.Count}件見つかりました（{successCount}件をコピーしました）";
            }
            catch (Exception ex)
            {
                StatusMessage = $"コピーエラー: {ex.Message}";
                MessageBox.Show($"ファイルのコピー中にエラーが発生しました。\n{ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        /// <summary>
        /// 収集が実行可能かどうか
        /// </summary>
        private bool CanCollect()
        {
            return !IsCollecting;
        }

        /// <summary>
        /// プロパティ変更時にコマンドの実行可能性を更新
        /// </summary>
        partial void OnIsCollectingChanged(bool value)
        {
            CollectFoundationDrawingsCommand.NotifyCanExecuteChanged();
        }
    }
}


