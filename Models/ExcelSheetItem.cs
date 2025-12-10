namespace Yellow.Models
{
    /// <summary>
    /// エクセルシート情報
    /// </summary>
    public class ExcelSheetItem
    {
        /// <summary>
        /// シート名
        /// </summary>
        public string SheetName { get; set; } = string.Empty;

        /// <summary>
        /// ファイルパス
        /// </summary>
        public string FilePath { get; set; } = string.Empty;
    }
}

