using System;
using System.Globalization;
using System.Linq;
using System.Windows.Data;
using Yellow.Models;

namespace Yellow.Helpers
{
    /// <summary>
    /// グループ内のすべてのアイテムが完成しているかどうかを判定するコンバーター
    /// </summary>
    public class GroupCompletionConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length == 0)
            {
                return false;
            }

            if (values[0] is CollectionViewGroup group)
            {
                return group.Items
                            .OfType<ProgressStatus>()
                            .All(item => item.IsCompleted);
            }

            return false;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}

