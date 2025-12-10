using System;

namespace Yellow.Models
{
    /// <summary>
    /// アプリケーション設定
    /// </summary>
    public class AppSettings
    {
        /// <summary>
        /// 検索対象パス
        /// </summary>
        public string SearchPath { get; set; } = string.Empty;

        /// <summary>
        /// 基礎図面の保管先パス（デフォルトはデスクトップ）
        /// </summary>
        public string FoundationDrawingsSavePath { get; set; } = 
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

        /// <summary>
        /// エクセルデータのパス
        /// </summary>
        public string ExcelDataPath { get; set; } = string.Empty;
    }
}


