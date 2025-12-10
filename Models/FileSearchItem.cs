using System;

namespace Yellow.Models
{
    /// <summary>
    /// ファイル検索結果アイテム
    /// </summary>
    public class FileSearchItem
    {
        /// <summary>
        /// ファイル名またはディレクトリ名
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// フルパス
        /// </summary>
        public string FullPath { get; set; } = string.Empty;

        /// <summary>
        /// ファイルサイズ（バイト）。ディレクトリの場合は0
        /// </summary>
        public long Size { get; set; }

        /// <summary>
        /// ファイルサイズの表示用文字列
        /// </summary>
        public string SizeDisplay => IsDirectory ? "-" : FormatFileSize(Size);

        /// <summary>
        /// 更新日時
        /// </summary>
        public DateTime LastWriteTime { get; set; }

        /// <summary>
        /// 更新日時の表示用文字列
        /// </summary>
        public string LastWriteTimeDisplay => LastWriteTime.ToString("yyyy/MM/dd HH:mm:ss");

        /// <summary>
        /// ディレクトリかどうか
        /// </summary>
        public bool IsDirectory { get; set; }

        /// <summary>
        /// ファイルサイズを読みやすい形式に変換
        /// </summary>
        private static string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }
}



