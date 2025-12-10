using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Yellow.Services
{
    /// <summary>
    /// Excel操作サービス
    /// </summary>
    public class ExcelService
    {
        // Windows Shell API for shortcut resolution
        [ComImport]
        [Guid("000214F9-0000-0000-C000-000000000046")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellLink
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cchMaxPath, out IntPtr pfd, int fFlags);
            void GetIDList(out IntPtr ppidl);
            void SetIDList(IntPtr pidl);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cchMaxName);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cchMaxPath);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cchMaxPath);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
            void GetHotkey(out short pwHotkey);
            void SetHotkey(short wHotkey);
            void GetShowCmd(out int piShowCmd);
            void SetShowCmd(int iShowCmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cchIconPath, out int piIcon);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, int dwReserved);
            void Resolve(IntPtr hwnd, int fFlags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
        }

        [ComImport]
        [ClassInterface(ClassInterfaceType.None)]
        [Guid("00021401-0000-0000-C000-000000000046")]
        private class ShellLink
        {
        }

        /// <summary>
        /// ショートカットファイル（.lnk）から実際のファイルパスを取得
        /// </summary>
        public string ResolveShortcut(string shortcutPath)
        {
            if (!File.Exists(shortcutPath))
            {
                throw new FileNotFoundException($"ショートカットファイルが見つかりません: {shortcutPath}");
            }

            if (!shortcutPath.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
            {
                // ショートカットでない場合はそのまま返す
                return shortcutPath;
            }

            try
            {
                var shellLink = (IShellLink)new ShellLink();
                var persistFile = (IPersistFile)shellLink;
                persistFile.Load(shortcutPath, 0);

                var path = new StringBuilder(260);
                shellLink.GetPath(path, path.Capacity, out _, 0);

                var resolvedPath = path.ToString();
                if (string.IsNullOrEmpty(resolvedPath))
                {
                    throw new Exception("ショートカットのリンク先が取得できませんでした");
                }

                return resolvedPath;
            }
            catch (Exception ex)
            {
                throw new Exception($"ショートカットを解決できませんでした: {ex.Message}", ex);
            }
        }

        [ComImport]
        [Guid("0000010c-0000-0000-c000-000000000046")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPersistFile
        {
            void GetClassID(out Guid pClassID);
            void IsDirty();
            void Load([In, MarshalAs(UnmanagedType.LPWStr)] string pszFileName, uint dwMode);
            void Save([In, MarshalAs(UnmanagedType.LPWStr)] string pszFileName, [In, MarshalAs(UnmanagedType.Bool)] bool fRemember);
            void SaveCompleted([In, MarshalAs(UnmanagedType.LPWStr)] string pszFileName);
            void GetCurFile([In, MarshalAs(UnmanagedType.LPWStr)] string ppszFileName);
        }
        /// <summary>
        /// エクセルファイルを開く
        /// </summary>
        public XLWorkbook OpenWorkbook(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"ファイルが見つかりません: {filePath}");
            }

            try
            {
                return new XLWorkbook(filePath);
            }
            catch (Exception ex)
            {
                throw new Exception($"エクセルファイルを開けませんでした: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// エクセルファイルのシート名一覧を取得
        /// </summary>
        public List<string> GetSheetNames(string filePath)
        {
            using var workbook = OpenWorkbook(filePath);
            return workbook.Worksheets.Select(ws => ws.Name).ToList();
        }

        /// <summary>
        /// シートのデータをDataTableとして取得
        /// </summary>
        public DataTable GetSheetData(string filePath, string sheetName)
        {
            using var workbook = OpenWorkbook(filePath);
            var worksheet = workbook.Worksheet(sheetName);
            
            if (worksheet == null)
            {
                throw new Exception($"シート '{sheetName}' が見つかりません");
            }

            var dataTable = new DataTable();
            
            // ヘッダー行を取得
            var firstRow = worksheet.FirstRowUsed();
            if (firstRow == null)
            {
                return dataTable; // 空のシート
            }

            var headerRow = firstRow;
            foreach (var cell in headerRow.CellsUsed())
            {
                dataTable.Columns.Add(cell.GetString() ?? $"Column{cell.Address.ColumnNumber}");
            }

            // データ行を取得
            var dataRows = worksheet.RowsUsed().Skip(1); // ヘッダー行をスキップ
            foreach (var row in dataRows)
            {
                var dataRow = dataTable.NewRow();
                for (int i = 0; i < dataTable.Columns.Count; i++)
                {
                    var cell = row.Cell(i + 1);
                    dataRow[i] = cell.GetString() ?? cell.GetValue<string>();
                }
                dataTable.Rows.Add(dataRow);
            }

            return dataTable;
        }

        /// <summary>
        /// 新しいエクセルファイルを作成
        /// </summary>
        public XLWorkbook CreateWorkbook()
        {
            return new XLWorkbook();
        }

        /// <summary>
        /// エクセルファイルを保存
        /// </summary>
        public void SaveWorkbook(XLWorkbook workbook, string filePath)
        {
            try
            {
                workbook.SaveAs(filePath);
            }
            catch (Exception ex)
            {
                throw new Exception($"エクセルファイルを保存できませんでした: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// DataTableをエクセルシートに書き込む
        /// </summary>
        public void WriteDataTableToSheet(XLWorkbook workbook, DataTable dataTable, string sheetName)
        {
            var worksheet = workbook.Worksheets.Add(sheetName);
            
            // ヘッダー行を書き込み
            for (int i = 0; i < dataTable.Columns.Count; i++)
            {
                worksheet.Cell(1, i + 1).Value = dataTable.Columns[i].ColumnName;
            }

            // データ行を書き込み
            for (int row = 0; row < dataTable.Rows.Count; row++)
            {
                for (int col = 0; col < dataTable.Columns.Count; col++)
                {
                    var cellValue = dataTable.Rows[row][col];
                    if (cellValue != null && cellValue != DBNull.Value)
                    {
                        worksheet.Cell(row + 2, col + 1).Value = cellValue.ToString();
                    }
                }
            }

            // ヘッダー行のスタイルを設定
            var headerRange = worksheet.Range(1, 1, 1, dataTable.Columns.Count);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
        }

        /// <summary>
        /// エクセルファイルの詳細構造を取得
        /// </summary>
        public Models.WorkbookStructure GetWorkbookStructure(string filePath)
        {
            // ショートカットの場合は解決
            var resolvedPath = filePath;
            if (filePath.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
            {
                resolvedPath = ResolveShortcut(filePath);
            }

            using var workbook = OpenWorkbook(resolvedPath);
            var structure = new Models.WorkbookStructure
            {
                FilePath = resolvedPath
            };

            foreach (var worksheet in workbook.Worksheets)
            {
                var sheetStructure = new Models.SheetStructure
                {
                    SheetName = worksheet.Name
                };

                var range = worksheet.RangeUsed();
                if (range != null)
                {
                    sheetStructure.HasData = true;
                    sheetStructure.StartRow = range.FirstRow().RowNumber();
                    sheetStructure.StartColumn = range.FirstColumn().ColumnNumber();
                    sheetStructure.EndRow = range.LastRow().RowNumber();
                    sheetStructure.EndColumn = range.LastColumn().ColumnNumber();
                    sheetStructure.RowCount = sheetStructure.EndRow - sheetStructure.StartRow + 1;
                    sheetStructure.ColumnCount = sheetStructure.EndColumn - sheetStructure.StartColumn + 1;
                    sheetStructure.UsedRangeAddress = range.RangeAddress?.ToString() ?? "不明";
                }
                else
                {
                    sheetStructure.HasData = false;
                    sheetStructure.RowCount = 0;
                    sheetStructure.ColumnCount = 0;
                    sheetStructure.UsedRangeAddress = "空";
                }

                structure.Sheets.Add(sheetStructure);
            }

            return structure;
        }

        /// <summary>
        /// 列名（A, B, C, AA等）を列番号に変換
        /// </summary>
        public int ColumnNameToNumber(string columnName)
        {
            if (string.IsNullOrEmpty(columnName))
            {
                throw new ArgumentException("列名が空です", nameof(columnName));
            }

            try
            {
                columnName = columnName.ToUpperInvariant();
                int result = 0;
                for (int i = 0; i < columnName.Length; i++)
                {
                    result = result * 26 + (columnName[i] - 'A' + 1);
                }
                return result;
            }
            catch (Exception ex)
            {
                throw new Exception($"列名 '{columnName}' を列番号に変換できませんでした: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 指定範囲のセルデータを取得（製造予定表用）
        /// </summary>
        /// <param name="filePath">ファイルパス</param>
        /// <param name="sheetName">シート名</param>
        /// <param name="headerRow">ヘッダー行（行139）</param>
        /// <param name="startRow">開始行（行140）</param>
        /// <param name="endRow">終了行（行400）</param>
        /// <param name="columnAddresses">対象列（A, C, F, H, K, M, O, Q, S, U, W, Y, AA, AC, AE, AG, AI, AK, AN, AO, AQ）</param>
        /// <returns>行データのリスト（各要素は列名と値のDictionary）</returns>
        public List<Dictionary<string, object>> GetCellRangeData(
            string filePath,
            string sheetName,
            int headerRow,
            int startRow,
            int endRow,
            List<string> columnAddresses)
        {
            // ショートカットの場合は解決
            var resolvedPath = filePath;
            if (filePath.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
            {
                resolvedPath = ResolveShortcut(filePath);
            }

            using var workbook = OpenWorkbook(resolvedPath);
            var worksheet = workbook.Worksheet(sheetName);

            if (worksheet == null)
            {
                throw new Exception($"シート '{sheetName}' が見つかりません");
            }

            var result = new List<Dictionary<string, object>>();

            // ヘッダー行から列名を取得
            var headerNames = new Dictionary<int, string>();
            foreach (var colAddr in columnAddresses)
            {
                var colNum = ColumnNameToNumber(colAddr);
                var headerCell = worksheet.Cell(headerRow, colNum);
                var headerName = headerCell.GetString() ?? headerCell.GetValue<string>() ?? colAddr;
                headerNames[colNum] = headerName;
            }

            // データ行を取得
            for (int row = startRow; row <= endRow; row++)
            {
                var rowData = new Dictionary<string, object>();
                bool hasData = false;

                foreach (var colAddr in columnAddresses)
                {
                    var colNum = ColumnNameToNumber(colAddr);
                    var cell = worksheet.Cell(row, colNum);

                    // 日付形式（YYYY/mm/dd）の場合はテキストとして取得
                    object cellValue;
                    if (cell.HasFormula || cell.Style.NumberFormat.Format.Contains("yyyy") || 
                        cell.Style.NumberFormat.Format.Contains("mm") || cell.Style.NumberFormat.Format.Contains("dd"))
                    {
                        // 日付形式の可能性がある場合はテキストとして取得
                        cellValue = cell.GetString() ?? cell.GetFormattedString() ?? string.Empty;
                    }
                    else
                    {
                        cellValue = cell.GetString() ?? cell.GetValue<object>() ?? string.Empty;
                    }

                    var headerName = headerNames[colNum];
                    rowData[headerName] = cellValue;

                    if (cellValue != null && !string.IsNullOrEmpty(cellValue.ToString()))
                    {
                        hasData = true;
                    }
                }

                // データがある行のみ追加
                if (hasData)
                {
                    result.Add(rowData);
                }
            }

            return result;
        }
    }
}

