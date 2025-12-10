using System.Collections.Generic;

namespace Yellow.Models
{
    /// <summary>
    /// Excelの1行分のデータを保持するモデル
    /// </summary>
    public class ExcelRowData
    {
        private readonly Dictionary<string, object> _values;

        /// <summary>
        /// グループ化に使用するキー（列A + 列Fのパターン）
        /// </summary>
        public string GroupKey { get; set; } = string.Empty;

        /// <summary>
        /// 列Aの値
        /// </summary>
        public string ColumnA { get; set; } = string.Empty;

        /// <summary>
        /// 列Fの値
        /// </summary>
        public string ColumnF { get; set; } = string.Empty;

        /// <summary>
        /// セル値の辞書を指定して初期化
        /// </summary>
        public ExcelRowData(Dictionary<string, object> values)
        {
            _values = values ?? new Dictionary<string, object>();
        }

        /// <summary>
        /// 列ヘッダー名からセル値を取得
        /// </summary>
        public object? GetValue(string? headerName)
        {
            if (string.IsNullOrWhiteSpace(headerName))
            {
                return null;
            }

            return _values.TryGetValue(headerName, out var value) ? value : null;
        }
    }
}



