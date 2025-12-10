using System;
using System.Globalization;
using System.Windows.Data;

namespace Yellow.Helpers
{
    /// <summary>
    /// ブール値を種類文字列に変換するコンバーター
    /// </summary>
    public class BooleanToTypeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isDirectory)
            {
                return isDirectory ? "フォルダ" : "ファイル";
            }
            return "不明";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}



