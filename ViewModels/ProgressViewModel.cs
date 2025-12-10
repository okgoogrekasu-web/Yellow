using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Yellow.Models;
using Yellow.Services;

namespace Yellow.ViewModels
{
    /// <summary>
    /// 作業進捗管理ViewModel
    /// </summary>
    public partial class ProgressViewModel : ObservableObject
    {
        private readonly ProgressService _progressService;
        private readonly ExcelService _excelService;
        private readonly SettingsService _settingsService;
        private CancellationTokenSource? _autoSaveCancellationTokenSource;
        private readonly object _autoSaveLock = new object();
        private int _groupRefreshToken;

        [ObservableProperty]
        private ObservableCollection<ProgressStatus> _progressItems = new();

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        [ObservableProperty]
        private bool _isLoading;

        /// <summary>
        /// グループ状態更新トークン
        /// </summary>
        public int GroupRefreshToken
        {
            get => _groupRefreshToken;
            private set => SetProperty(ref _groupRefreshToken, value);
        }

        public ProgressViewModel()
        {
            _progressService = new ProgressService();
            _excelService = new ExcelService();
            _settingsService = new SettingsService();
            LoadProgressData();
        }

        /// <summary>
        /// 進捗データを読み込む
        /// </summary>
        private void LoadProgressData()
        {
            try
            {
                IsLoading = true;
                StatusMessage = "データを読み込み中...";

                // 設定からエクセルデータのパスを取得
                var settings = _settingsService.LoadSettings();
                if (string.IsNullOrEmpty(settings.ExcelDataPath) || !System.IO.File.Exists(settings.ExcelDataPath))
                {
                    StatusMessage = "エクセルデータファイルが設定されていません";
                    return;
                }

                // エクセルデータを読み込んでグループキーを取得
                var resolvedPath = settings.ExcelDataPath;
                if (settings.ExcelDataPath.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                {
                    resolvedPath = _excelService.ResolveShortcut(settings.ExcelDataPath);
                }

                var sheetNames = _excelService.GetSheetNames(resolvedPath);
                if (sheetNames.Count == 0)
                {
                    StatusMessage = "シートが見つかりません";
                    return;
                }

                var sheetName = sheetNames[0];
                var targetColumns = new List<string> { "A", "C", "F", "H", "K", "M", "O", "Q", "S", "U", "W", "Y", "AA", "AC", "AE", "AG", "AI", "AK", "AN", "AO", "AQ" };
                var headerRow = 139;
                var startRow = 140;
                var endRow = 400;

                using var workbook = _excelService.OpenWorkbook(resolvedPath);
                var worksheet = workbook.Worksheet(sheetName);
                if (worksheet == null)
                {
                    StatusMessage = $"シート '{sheetName}' が見つかりません";
                    return;
                }

                // 列ヘッダー名を取得
                var columnHeaders = new List<string>();
                foreach (var colAddr in targetColumns)
                {
                    var colNum = _excelService.ColumnNameToNumber(colAddr);
                    var headerCell = worksheet.Cell(headerRow, colNum);
                    var headerName = headerCell.GetString() ?? headerCell.GetValue<string>() ?? colAddr;
                    columnHeaders.Add(headerName);
                }

                var columnAHeader = columnHeaders[0];
                var columnFHeader = columnHeaders[2];

                // データを読み込んで各行ごとに進捗キーを生成
                var rowDataList = _excelService.GetCellRangeData(resolvedPath, sheetName, headerRow, startRow, endRow, targetColumns);
                var progressKeys = new Dictionary<string, (string ColumnA, string ColumnF)>();

                foreach (var rowData in rowDataList)
                {
                    var columnA = rowData.ContainsKey(columnAHeader) ? rowData[columnAHeader]?.ToString() ?? string.Empty : string.Empty;
                    var columnF = rowData.ContainsKey(columnFHeader) ? rowData[columnFHeader]?.ToString() ?? string.Empty : string.Empty;

                    if (string.IsNullOrWhiteSpace(columnA) && string.IsNullOrWhiteSpace(columnF))
                    {
                        continue;
                    }

                    // 進捗キーは列A + "_" + 列Fの実際の値
                    var progressKey = $"{columnA}_{columnF}";
                    if (!progressKeys.ContainsKey(progressKey))
                    {
                        progressKeys[progressKey] = (columnA, columnF);
                    }
                }

                // 保存済みの進捗データを読み込む
                var savedProgress = _progressService.LoadProgress();

                // 進捗アイテムを生成（各行ごと）
                ProgressItems.Clear();
                GroupRefreshToken = 0;
                foreach (var kvp in progressKeys.OrderBy(k => k.Key))
                {
                    var progressKey = kvp.Key;
                    var (columnA, columnF) = kvp.Value;

                    ProgressStatus progressItem;
                    if (savedProgress.TryGetValue(progressKey, out var existingProgress))
                    {
                        // 既存の進捗データを使用（列Aと列Fの値が変更されている可能性があるので更新）
                        var pattern = Helpers.PatternExtractor.ExtractPattern(columnF);
                        var groupKey = $"{columnA}_{pattern}";
                        existingProgress.ColumnA = columnA;
                        existingProgress.ColumnF = columnF;
                        existingProgress.ColumnFPattern = pattern;
                        existingProgress.GroupKey = groupKey;
                        progressItem = existingProgress;
                    }
                    else
                    {
                        // 新しい進捗アイテムを作成
                        var pattern = Helpers.PatternExtractor.ExtractPattern(columnF);
                        var groupKey = $"{columnA}_{pattern}";
                        progressItem = new ProgressStatus
                        {
                            ProgressKey = progressKey,
                            GroupKey = groupKey,
                            ColumnA = columnA,
                            ColumnF = columnF,
                            ColumnFPattern = pattern
                        };
                    }

                    // プロパティ変更イベントを購読して自動保存を実行
                    progressItem.PropertyChanged += ProgressItem_PropertyChanged;
                    ProgressItems.Add(progressItem);
                }

                StatusMessage = $"データ読み込み完了: {ProgressItems.Count}行";
                IncrementGroupRefreshToken();
            }
            catch (Exception ex)
            {
                var pathInfo = _settingsService.LoadSettings().ExcelDataPath;
                var detail = ex.InnerException != null
                    ? $"{ex.Message} / Inner: {ex.InnerException.Message}"
                    : ex.Message;
                StatusMessage = $"エラー: {detail}";
                MessageBox.Show(
                    $"データの読み込みに失敗しました。\n" +
                    $"パス: {pathInfo}\n" +
                    $"原因: {detail}",
                    "エラー",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }


        /// <summary>
        /// 進捗アイテムのプロパティ変更イベントハンドラー
        /// </summary>
        private void ProgressItem_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            // 進捗状態のプロパティが変更された場合のみ自動保存
            if (e.PropertyName == nameof(ProgressStatus.ProcessingDrawing) ||
                e.PropertyName == nameof(ProgressStatus.MaterialProcessing) ||
                e.PropertyName == nameof(ProgressStatus.PanelAssembly) ||
                e.PropertyName == nameof(ProgressStatus.PanelWork) ||
                e.PropertyName == nameof(ProgressStatus.Grounding))
            {
                // 自動保存をスケジュール（連続変更に対応するため、少し待ってから保存）
                ScheduleAutoSave();
                IncrementGroupRefreshToken();
            }
        }

        /// <summary>
        /// 自動保存をスケジュール
        /// </summary>
        private void ScheduleAutoSave()
        {
            lock (_autoSaveLock)
            {
                // 既存のタイマーをキャンセル
                _autoSaveCancellationTokenSource?.Cancel();
                _autoSaveCancellationTokenSource = new CancellationTokenSource();

                var token = _autoSaveCancellationTokenSource.Token;

                // 1秒後に自動保存を実行
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await Task.Delay(1000, token);
                        if (!token.IsCancellationRequested)
                        {
                            Application.Current.Dispatcher.Invoke(() =>
                            {
                                AutoSaveProgress();
                            });
                        }
                    }
                    catch (TaskCanceledException)
                    {
                        // キャンセルされた場合は何もしない
                    }
                }, token);
            }
        }

        /// <summary>
        /// グループ状態更新用トークンをインクリメント
        /// </summary>
        private void IncrementGroupRefreshToken()
        {
            GroupRefreshToken++;
        }

        /// <summary>
        /// 進捗データを自動保存
        /// </summary>
        private void AutoSaveProgress()
        {
            try
            {
                var progressData = ProgressItems.ToDictionary(p => p.ProgressKey, p => p);
                _progressService.SaveProgress(progressData);
                StatusMessage = "進捗データを自動保存しました";
            }
            catch (Exception ex)
            {
                StatusMessage = $"自動保存エラー: {ex.Message}";
            }
        }

        /// <summary>
        /// 進捗データを保存
        /// </summary>
        [RelayCommand]
        private void SaveProgress()
        {
            try
            {
                var progressData = ProgressItems.ToDictionary(p => p.ProgressKey, p => p);
                _progressService.SaveProgress(progressData);
                StatusMessage = "進捗データを保存しました";
                MessageBox.Show("進捗データを保存しました。", "情報", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StatusMessage = $"保存エラー: {ex.Message}";
                MessageBox.Show($"進捗データの保存に失敗しました。\n{ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

