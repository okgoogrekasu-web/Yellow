using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Yellow.Views
{
    /// <summary>
    /// ProgressWindow.xaml の相互作用ロジック
    /// </summary>
    public partial class ProgressWindow : Window
    {
        private DateTime _lastClickTime = DateTime.MinValue;
        private const int DoubleClickDelay = 300; // ミリ秒
        private Border? _lastClickedBorder;

        public ProgressWindow()
        {
            InitializeComponent();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        /// <summary>
        /// グループヘッダーのマウスクリックイベントハンドラー（ダブルクリック検出）
        /// </summary>
        private void GroupHeader_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border)
            {
                var currentTime = DateTime.Now;
                var timeSinceLastClick = (currentTime - _lastClickTime).TotalMilliseconds;

                if (timeSinceLastClick < DoubleClickDelay && _lastClickedBorder == border)
                {
                    // ダブルクリック検出
                    var expander = FindVisualParent<Expander>(border);
                    if (expander != null)
                    {
                        expander.IsExpanded = !expander.IsExpanded;
                        e.Handled = true;
                    }
                    _lastClickTime = DateTime.MinValue;
                    _lastClickedBorder = null;
                }
                else
                {
                    // シングルクリック（Expanderのデフォルト動作を防ぐ）
                    _lastClickTime = currentTime;
                    _lastClickedBorder = border;
                    e.Handled = true;
                }
            }
        }

        /// <summary>
        /// ビジュアルツリーから親要素を検索
        /// </summary>
        private static T? FindVisualParent<T>(System.Windows.DependencyObject child) where T : System.Windows.DependencyObject
        {
            var parentObject = System.Windows.Media.VisualTreeHelper.GetParent(child);
            if (parentObject == null) return null;
            if (parentObject is T parent) return parent;
            return FindVisualParent<T>(parentObject);
        }
    }
}

