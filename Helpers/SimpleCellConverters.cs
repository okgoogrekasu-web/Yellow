using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using Yellow.Models;

namespace Yellow.Helpers
{
    /// <summary>
    /// ExcelRowData からセル値を取り出すコンバーター
    /// </summary>
    public class SimpleCellValueConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not ExcelRowData row || parameter is not string header)
            {
                return string.Empty;
            }

            var cellValue = row.GetValue(header);
            return cellValue?.ToString() ?? string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// セル背景色を決定するコンバーター（現状は透過を返す）
    /// </summary>
    public class SimpleCellBackgroundConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // 拡張用のプレースホルダー。必要に応じて条件着色を実装。
            return Brushes.Transparent;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}



