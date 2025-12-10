using System.Collections.Generic;

namespace Yellow.Models
{
    /// <summary>
    /// エクセルブックの構造情報
    /// </summary>
    public class WorkbookStructure
    {
        /// <summary>
        /// ファイルパス
        /// </summary>
        public string FilePath { get; set; } = string.Empty;

        /// <summary>
        /// シート情報の一覧
        /// </summary>
        public List<SheetStructure> Sheets { get; set; } = new();
    }

    /// <summary>
    /// シートの構造情報
    /// </summary>
    public class SheetStructure
    {
        /// <summary>
        /// シート名
        /// </summary>
        public string SheetName { get; set; } = string.Empty;

        /// <summary>
        /// 使用されている行数
        /// </summary>
        public int RowCount { get; set; }

        /// <summary>
        /// 使用されている列数
        /// </summary>
        public int ColumnCount { get; set; }

        /// <summary>
        /// 使用範囲の開始行（1ベース）
        /// </summary>
        public int StartRow { get; set; }

        /// <summary>
        /// 使用範囲の開始列（1ベース）
        /// </summary>
        public int StartColumn { get; set; }

        /// <summary>
        /// 使用範囲の終了行（1ベース）
        /// </summary>
        public int EndRow { get; set; }

        /// <summary>
        /// 使用範囲の終了列（1ベース）
        /// </summary>
        public int EndColumn { get; set; }

        /// <summary>
        /// 使用範囲のアドレス（例: A1:C10）
        /// </summary>
        public string UsedRangeAddress { get; set; } = string.Empty;

        /// <summary>
        /// データが存在するかどうか
        /// </summary>
        public bool HasData { get; set; }
    }
}


