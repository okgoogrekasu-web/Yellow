using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using Yellow.Models;
using Yellow.Services;

namespace Yellow.ViewModels
{
    /// <summary>
    /// シンプルエクセル表示ViewModel
    /// </summary>
    public partial class SimpleExcelViewViewModel : ObservableObject
    {
        private readonly ExcelService _excelService;
        private readonly SettingsService _settingsService;

        [ObservableProperty]
        private ObservableCollection<Models.ExcelRowData> _rows = new();

        [ObservableProperty]
        private List<string> _columnHeaders = new();

        [ObservableProperty]
        private string _statusMessage = "エクセルファイルを選択してください";

        [ObservableProperty]
        private bool _isLoading;

        [ObservableProperty]
        private string _selectedFilePath = string.Empty;

        [ObservableProperty]
        private bool _isMinimalView = false;

        [ObservableProperty]
        private ObservableCollection<Models.MinimalRowData> _minimalRows = new();

        /// <summary>
        /// 列更新が必要なときに発火するイベント
        /// </summary>
        public event EventHandler? ColumnsNeedUpdate;

        public SimpleExcelViewViewModel()
        {
            _excelService = new ExcelService();
            _settingsService = new SettingsService();
            LoadSettings();
        }

        /// <summary>
        /// 設定を読み込んで自動的にデータを読み込む
        /// </summary>
        private void LoadSettings()
        {
            var settings = _settingsService.LoadSettings();
            if (!string.IsNullOrEmpty(settings.ExcelDataPath) && System.IO.File.Exists(settings.ExcelDataPath))
            {
                SelectedFilePath = settings.ExcelDataPath;
                // 設定から読み込んだパスで自動的にデータを読み込む
                LoadExcelData();
            }
        }

        /// <summary>
        /// エクセルファイル選択コマンド
        /// </summary>
        [RelayCommand]
        private void SelectExcelFile()
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Excel Files (*.xlsx;*.xlsm;*.xls)|*.xlsx;*.xlsm;*.xls|ショートカット (*.lnk)|*.lnk|All Files (*.*)|*.*",
                Title = "エクセルファイルを選択"
            };

            if (dialog.ShowDialog() == true)
            {
                SelectedFilePath = dialog.FileName;
                LoadExcelData();
            }
        }

        /// <summary>
        /// エクセルデータを読み込む
        /// </summary>
        private void LoadExcelData()
        {
            if (string.IsNullOrEmpty(SelectedFilePath))
            {
                return;
            }

            try
            {
                IsLoading = true;
                StatusMessage = "データを読み込み中...";

                // ショートカットの場合は解決
                var resolvedPath = SelectedFilePath;
                if (SelectedFilePath.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                {
                    resolvedPath = _excelService.ResolveShortcut(SelectedFilePath);
                }

                // シート名を取得（最初のシートを使用）
                var sheetNames = _excelService.GetSheetNames(resolvedPath);
                if (sheetNames.Count == 0)
                {
                    throw new Exception("シートが見つかりません");
                }

                var sheetName = sheetNames[0];

                // 対象列
                var targetColumns = new List<string> { "A", "C", "F", "H", "K", "M", "O", "Q", "S", "U", "W", "Y", "AA", "AC", "AE", "AG", "AI", "AK", "AN", "AO", "AQ" };

                // ヘッダー行（行139）から列名を取得
                var headerRow = 139;
                ColumnHeaders.Clear();
                
                using var workbook = _excelService.OpenWorkbook(resolvedPath);
                var worksheet = workbook.Worksheet(sheetName);
                if (worksheet == null)
                {
                    throw new Exception($"シート '{sheetName}' が見つかりません");
                }

                foreach (var colAddr in targetColumns)
                {
                    var colNum = _excelService.ColumnNameToNumber(colAddr);
                    var headerCell = worksheet.Cell(headerRow, colNum);
                    var headerName = headerCell.GetString() ?? headerCell.GetValue<string>() ?? colAddr;
                    ColumnHeaders.Add(headerName);
                }

                // データ範囲（行140～行400）を取得
                var startRow = 140;
                var endRow = 400;
                var rowDataList = _excelService.GetCellRangeData(resolvedPath, sheetName, headerRow, startRow, endRow, targetColumns);

                // 列Aと列Fのヘッダー名を取得
                var columnAHeader = ColumnHeaders[0]; // A列は最初
                var columnFHeader = ColumnHeaders[2]; // F列は3番目（A, C, F）

                // 行データを設定し、グループキーを生成
                Rows.Clear();
                foreach (var rowData in rowDataList)
                {
                    var excelRowData = new Models.ExcelRowData(rowData);
                    
                    // 列Aと列Fの値を取得
                    if (rowData.ContainsKey(columnAHeader))
                    {
                        excelRowData.ColumnA = rowData[columnAHeader]?.ToString() ?? string.Empty;
                    }
                    if (rowData.ContainsKey(columnFHeader))
                    {
                        excelRowData.ColumnF = rowData[columnFHeader]?.ToString() ?? string.Empty;
                    }

                    // 列Aまたは列Fが空の場合はスキップ
                    if (string.IsNullOrWhiteSpace(excelRowData.ColumnA) && string.IsNullOrWhiteSpace(excelRowData.ColumnF))
                    {
                        continue;
                    }

                    // パターンを抽出してグループキーを生成
                    var pattern = Helpers.PatternExtractor.ExtractPattern(excelRowData.ColumnF);
                    excelRowData.GroupKey = $"{excelRowData.ColumnA}_{pattern}";

                    Rows.Add(excelRowData);
                }

                StatusMessage = $"データ読み込み完了: {Rows.Count}行";

                // 最小表示用データを生成
                GenerateMinimalViewData();

                // 列ヘッダーと行データの更新を通知
                OnPropertyChanged(nameof(ColumnHeaders));
                OnPropertyChanged(nameof(Rows));
                OnPropertyChanged(nameof(MinimalRows));

                // 列更新イベントを発火
                ColumnsNeedUpdate?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                var detail = ex.InnerException != null
                    ? $"{ex.Message} / Inner: {ex.InnerException.Message}"
                    : ex.Message;
                StatusMessage = $"エラー: {detail}";
                MessageBox.Show(
                    $"データの読み込みに失敗しました。\n" +
                    $"パス: {SelectedFilePath}\n" +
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
        /// 表示モード切り替えコマンド
        /// </summary>
        [RelayCommand]
        private void ToggleViewMode()
        {
            IsMinimalView = !IsMinimalView;
            
            // 最小表示モードに切り替える場合は、データを再生成
            if (IsMinimalView && Rows.Count > 0)
            {
                GenerateMinimalViewData();
            }
            
            ColumnsNeedUpdate?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// 最小表示用データを生成
        /// </summary>
        private void GenerateMinimalViewData()
        {
            MinimalRows.Clear();

            if (Rows.Count == 0 || ColumnHeaders.Count == 0)
            {
                return;
            }

            // 列のインデックスを取得
            var columnAIndex = 0; // A列
            var columnCIndex = 1; // C列
            var columnFIndex = 2; // F列
            var columnMIndex = 5; // M列
            var columnYIndex = 11; // Y列
            var columnAKIndex = 17; // AK列
            var columnAOIndex = 19; // AO列
            var columnAQIndex = 20; // AQ列

            // 列ヘッダー名を取得
            var columnAHeader = ColumnHeaders[columnAIndex];
            var columnCHeader = ColumnHeaders[columnCIndex];
            var columnFHeader = ColumnHeaders[columnFIndex];
            var columnMHeader = ColumnHeaders[columnMIndex];
            var columnYHeader = ColumnHeaders[columnYIndex];
            var columnAKHeader = ColumnHeaders[columnAKIndex];
            var columnAOHeader = ColumnHeaders[columnAOIndex];
            var columnAQHeader = ColumnHeaders[columnAQIndex];

            // グループごとにデータを集約
            var groupedData = Rows.GroupBy(r => r.GroupKey);

            foreach (var group in groupedData)
            {
                var groupRows = group.ToList();
                if (groupRows.Count == 0)
                {
                    continue;
                }

                var minimalRow = new Models.MinimalRowData
                {
                    GroupKey = group.Key
                };

                // 列A: グループ内で同じなので最初の値を取得
                minimalRow.ColumnA = groupRows[0].ColumnA;

                // 列F: パターンで統一（既にGroupKeyに含まれている）
                var pattern = Helpers.PatternExtractor.ExtractPattern(groupRows[0].ColumnF);
                minimalRow.ColumnF = pattern;

                // 列C: グループ内で同じなので最初の値を取得
                minimalRow.ColumnC = groupRows[0].GetValue(columnCHeader)?.ToString() ?? string.Empty;

                // 列M: 英字部分を抽出し、行数をカウント
                var columnMValues = groupRows
                    .Select(r => r.GetValue(columnMHeader)?.ToString() ?? string.Empty)
                    .Where(v => !string.IsNullOrEmpty(v))
                    .ToList();

                if (columnMValues.Count > 0)
                {
                    // 最初の値から英字部分を抽出
                    var firstMValue = columnMValues[0];
                    var englishPart = ExtractEnglishPart(firstMValue);
                    var rowCount = groupRows.Count;
                    minimalRow.ColumnM = $"{englishPart}({rowCount})";
                }
                else
                {
                    minimalRow.ColumnM = $"({groupRows.Count})";
                }

                // 日付列の処理: 現時点より最も近い日付を優先（過去の日付が存在する場合は最も遠いものを採用）
                var now = DateTime.Now;

                // 列Y
                minimalRow.ColumnY = SelectNearestDate(groupRows, columnYHeader, now);

                // 列AK
                minimalRow.ColumnAK = SelectNearestDate(groupRows, columnAKHeader, now);

                // 列AO
                minimalRow.ColumnAO = SelectNearestDate(groupRows, columnAOHeader, now);

                // 列AQ
                minimalRow.ColumnAQ = SelectNearestDate(groupRows, columnAQHeader, now);

                MinimalRows.Add(minimalRow);
            }
            
            // コレクションの変更を通知
            OnPropertyChanged(nameof(MinimalRows));
        }

        /// <summary>
        /// 文字列から英字部分を抽出
        /// </summary>
        private string ExtractEnglishPart(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            // 英字部分を抽出
            var englishPart = System.Text.RegularExpressions.Regex.Match(value, @"^[A-Z]+").Value;
            return englishPart;
        }

        /// <summary>
        /// 日付列から最も適切な日付を選択
        /// 現時点より最も近い日付を優先（過去の日付が存在する場合は最も遠いものを採用）
        /// </summary>
        private string SelectNearestDate(List<Models.ExcelRowData> rows, string columnHeader, DateTime now)
        {
            var dates = new List<DateTime>();

            foreach (var row in rows)
            {
                var value = row.GetValue(columnHeader);
                if (value == null)
                {
                    continue;
                }

                string? dateStr = value.ToString();
                if (string.IsNullOrEmpty(dateStr))
                {
                    continue;
                }

                // MM/DD形式の場合は現在の年を付与
                if (System.Text.RegularExpressions.Regex.IsMatch(dateStr, @"^\d{1,2}/\d{1,2}$"))
                {
                    if (DateTime.TryParse($"{now.Year}/{dateStr}", out DateTime parsedDate))
                    {
                        dates.Add(parsedDate);
                    }
                }
                else if (DateTime.TryParse(dateStr, out DateTime parsedDate2))
                {
                    dates.Add(parsedDate2);
                }
            }

            if (dates.Count == 0)
            {
                return string.Empty;
            }

            // 未来の日付と過去の日付に分ける
            var futureDates = dates.Where(d => d > now).OrderBy(d => d).ToList();
            var pastDates = dates.Where(d => d <= now).OrderByDescending(d => d).ToList();

            DateTime selectedDate;

            if (futureDates.Count > 0)
            {
                // 未来の日付がある場合は最も近いものを選択
                selectedDate = futureDates[0];
            }
            else if (pastDates.Count > 0)
            {
                // 過去の日付のみの場合は最も遠いものを選択
                selectedDate = pastDates[0];
            }
            else
            {
                selectedDate = dates[0];
            }

            // MM/DD形式で返す
            return selectedDate.ToString("M/d");
        }
    }
}

