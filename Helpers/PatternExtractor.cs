using System.Text.RegularExpressions;

namespace Yellow.Helpers
{
    /// <summary>
    /// 列Fからパターンを抽出するヘルパークラス
    /// </summary>
    public static class PatternExtractor
    {
        /// <summary>
        /// 列Fの値からパターンを抽出
        /// "K#-#"、"K#-##" → "K#"
        /// "K##-#"、"K##-##" → "K##"
        /// "H#-#"、"H#-##"、"H#" → "H#"
        /// "H##-#"、"H##-##"、"H##" → "H##"
        /// </summary>
        public static string ExtractPattern(string columnFValue)
        {
            if (string.IsNullOrEmpty(columnFValue))
            {
                return string.Empty;
            }

            // K##-# または K##-## のパターン（K##で始まる）
            if (Regex.IsMatch(columnFValue, @"^K\d{2}-"))
            {
                return Regex.Match(columnFValue, @"^(K\d{2})").Groups[1].Value;
            }

            // K#-# または K#-## のパターン（K#で始まる、K##ではない）
            if (Regex.IsMatch(columnFValue, @"^K\d{1}-"))
            {
                return Regex.Match(columnFValue, @"^(K\d{1})").Groups[1].Value;
            }

            // H##-# または H##-## または H## のパターン（H##で始まる）
            if (Regex.IsMatch(columnFValue, @"^H\d{2}(?:-|$)"))
            {
                return Regex.Match(columnFValue, @"^(H\d{2})").Groups[1].Value;
            }

            // H#-# または H#-## または H# のパターン（H#で始まる、H##ではない）
            if (Regex.IsMatch(columnFValue, @"^H\d{1}(?:-|$)"))
            {
                return Regex.Match(columnFValue, @"^(H\d{1})").Groups[1].Value;
            }

            // パターンに一致しない場合はそのまま返す
            return columnFValue;
        }
    }
}
