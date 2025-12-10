using System;
using System.Globalization;
using System.Windows.Data;

namespace Yellow.Helpers
{
    /// <summary>
    /// Booleanを文字列に変換するコンバーター
    /// </summary>
    public class BooleanToStringConverter : IValueConverter
    {
        public string CompletedText { get; set; } = "完成";
        public string NotCompletedText { get; set; } = "未完成";

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                return boolValue ? CompletedText : NotCompletedText;
            }
            return NotCompletedText;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}


