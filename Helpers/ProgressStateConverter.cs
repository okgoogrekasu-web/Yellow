using System;
using System.Globalization;
using System.Windows.Data;
using Yellow.Models;

namespace Yellow.Helpers
{
    /// <summary>
    /// ProgressStateを日本語文字列に変換するコンバーター
    /// </summary>
    public class ProgressStateConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is ProgressState state)
            {
                return state switch
                {
                    ProgressState.NotStarted => "未着手",
                    ProgressState.Suspended => "中断",
                    ProgressState.Completed => "完了",
                    ProgressState.NotRequired => "不要",
                    _ => value.ToString() ?? string.Empty
                };
            }
            return string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string str)
            {
                return str switch
                {
                    "未着手" => ProgressState.NotStarted,
                    "中断" => ProgressState.Suspended,
                    "完了" => ProgressState.Completed,
                    "不要" => ProgressState.NotRequired,
                    _ => ProgressState.NotStarted
                };
            }
            return ProgressState.NotStarted;
        }
    }
}


