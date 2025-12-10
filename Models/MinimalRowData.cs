namespace Yellow.Models
{
    /// <summary>
    /// 最小表示用の行データ
    /// </summary>
    public class MinimalRowData
    {
        /// <summary>
        /// グループキー
        /// </summary>
        public string GroupKey { get; set; } = string.Empty;

        /// <summary>
        /// 列Aの値
        /// </summary>
        public string ColumnA { get; set; } = string.Empty;

        /// <summary>
        /// 列Fの値（パターン）
        /// </summary>
        public string ColumnF { get; set; } = string.Empty;

        /// <summary>
        /// 列Yの値（日付）
        /// </summary>
        public string ColumnY { get; set; } = string.Empty;

        /// <summary>
        /// 列Cの値
        /// </summary>
        public string ColumnC { get; set; } = string.Empty;

        /// <summary>
        /// 列Mの値（英字部分 + 行数）
        /// </summary>
        public string ColumnM { get; set; } = string.Empty;

        /// <summary>
        /// 列AKの値（日付）
        /// </summary>
        public string ColumnAK { get; set; } = string.Empty;

        /// <summary>
        /// 列AOの値（日付）
        /// </summary>
        public string ColumnAO { get; set; } = string.Empty;

        /// <summary>
        /// 列AQの値（日付）
        /// </summary>
        public string ColumnAQ { get; set; } = string.Empty;
    }
}
