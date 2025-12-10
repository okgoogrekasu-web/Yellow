using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using Yellow.Helpers;
using Yellow.ViewModels;

namespace Yellow.Views
{
    /// <summary>
    /// SimpleExcelViewWindow.xaml の相互作用ロジック
    /// </summary>
    public partial class SimpleExcelViewWindow : Window
    {
        public SimpleExcelViewWindow()
        {
            InitializeComponent();
            var viewModel = new SimpleExcelViewViewModel();
            DataContext = viewModel;

            // Loadedイベントで列を更新
            Loaded += (s, e) =>
            {
                UpdateDataGridColumns();
                // ウィンドウが画面外に出ないように調整
                AdjustWindowPosition();
            };

            // ViewModelの列更新イベントを購読
            viewModel.ColumnsNeedUpdate += (s, e) =>
            {
                Dispatcher.BeginInvoke(new System.Action(() => 
                {
                    UpdateDataGridColumns();
                    ResetScrollPosition(MainDataGrid);
                }), System.Windows.Threading.DispatcherPriority.Loaded);
            };

            // ViewModelのプロパティ変更を監視
            viewModel.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(SimpleExcelViewViewModel.ColumnHeaders) || 
                    e.PropertyName == nameof(SimpleExcelViewViewModel.Rows) ||
                    e.PropertyName == nameof(SimpleExcelViewViewModel.MinimalRows) ||
                    e.PropertyName == nameof(SimpleExcelViewViewModel.IsMinimalView))
                {
                    Dispatcher.BeginInvoke(new System.Action(() => 
                    {
                        UpdateDataGridColumns();
                        ResetScrollPosition(MainDataGrid);
                    }), System.Windows.Threading.DispatcherPriority.Loaded);
                }
            };
        }

        private void UpdateDataGridColumns()
        {
            var viewModel = DataContext as SimpleExcelViewViewModel;
            if (viewModel == null)
            {
                return;
            }

            // DataGridの列をクリア
            var dataGrid = MainDataGrid;
            if (dataGrid == null)
            {
                return;
            }

            // 列ヘッダーが空の場合は処理をスキップ
            if (viewModel.ColumnHeaders.Count == 0)
            {
                return;
            }

            dataGrid.Columns.Clear();

            // AlternationIndexを設定して交互の背景色を有効化
            dataGrid.AlternationCount = 2;

            // 表示モードに応じてItemsSourceを切り替え
            if (viewModel.IsMinimalView)
            {
                // 最小表示モード（グループ化なし）
                dataGrid.ItemsSource = viewModel.MinimalRows;
                UpdateMinimalViewColumns(viewModel, dataGrid);
            }
            else
            {
                // 全表示モード（グループ化あり）
                // CollectionViewSourceを動的に作成
                var viewSource = new CollectionViewSource
                {
                    Source = viewModel.Rows
                };
                viewSource.GroupDescriptions.Add(new PropertyGroupDescription("GroupKey"));
                
                // Viewを取得してItemsSourceに設定
                var view = viewSource.View;
                dataGrid.ItemsSource = view;
                
                // 列を生成
                UpdateFullViewColumns(viewModel, dataGrid);
            }
        }

        /// <summary>
        /// 全表示モードの列を生成
        /// </summary>
        private void UpdateFullViewColumns(SimpleExcelViewViewModel viewModel, DataGrid dataGrid)
        {
            if (viewModel.ColumnHeaders.Count == 0)
            {
                return;
            }

            // 列ヘッダー情報に基づいて列を生成
            for (int i = 0; i < viewModel.ColumnHeaders.Count; i++)
            {
                var headerName = viewModel.ColumnHeaders[i];

                // ExcelRowDataから値を取得するBinding
                var binding = new Binding(".")
                {
                    Mode = BindingMode.OneWay,
                    Converter = FindResource("SimpleCellValueConverter") as IValueConverter,
                    ConverterParameter = headerName
                };

                // 背景色用のBinding
                var backgroundBinding = new Binding(".")
                {
                    Mode = BindingMode.OneWay,
                    Converter = FindResource("SimpleCellBackgroundConverter") as IValueConverter,
                    ConverterParameter = headerName
                };

                // DataGridTextColumnを使用
                var column = new DataGridTextColumn
                {
                    Header = headerName,
                    Binding = binding,
                    Width = new DataGridLength(130)
                };

                // セルスタイルを設定（背景色用、境界線なし）
                var cellStyle = new System.Windows.Style(typeof(DataGridCell));
                cellStyle.Setters.Add(new System.Windows.Setter(DataGridCell.BackgroundProperty, backgroundBinding));
                cellStyle.Setters.Add(new System.Windows.Setter(DataGridCell.ForegroundProperty, new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(33, 33, 33))));
                cellStyle.Setters.Add(new System.Windows.Setter(DataGridCell.BorderBrushProperty, new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.Transparent)));
                cellStyle.Setters.Add(new System.Windows.Setter(DataGridCell.BorderThicknessProperty, new Thickness(0)));
                cellStyle.Setters.Add(new System.Windows.Setter(DataGridCell.PaddingProperty, new Thickness(8, 6, 8, 6)));
                cellStyle.Setters.Add(new System.Windows.Setter(DataGridCell.VerticalAlignmentProperty, VerticalAlignment.Center));
                cellStyle.Setters.Add(new System.Windows.Setter(DataGridCell.FontSizeProperty, 12.0));
                cellStyle.Setters.Add(new System.Windows.Setter(DataGridCell.FontFamilyProperty, new System.Windows.Media.FontFamily("Segoe UI")));
                
                // 選択時のトリガーを追加
                var selectedTrigger = new System.Windows.Trigger
                {
                    Property = DataGridCell.IsSelectedProperty,
                    Value = true
                };
                selectedTrigger.Setters.Add(new System.Windows.Setter(DataGridCell.ForegroundProperty, new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(33, 33, 33))));
                cellStyle.Triggers.Add(selectedTrigger);
                
                column.CellStyle = cellStyle;

                // ヘッダースタイルを設定
                var headerStyle = new System.Windows.Style(typeof(DataGridColumnHeader));
                headerStyle.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.BackgroundProperty, new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 245, 245))));
                headerStyle.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.ForegroundProperty, new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(66, 66, 66))));
                headerStyle.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.FontWeightProperty, System.Windows.FontWeights.SemiBold));
                headerStyle.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.FontSizeProperty, 12.0));
                headerStyle.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.FontFamilyProperty, new System.Windows.Media.FontFamily("Segoe UI")));
                headerStyle.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.BorderBrushProperty, new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(224, 224, 224))));
                headerStyle.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.BorderThicknessProperty, new Thickness(0, 0, 1, 2)));
                headerStyle.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.PaddingProperty, new Thickness(8, 8, 8, 8)));
                headerStyle.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
                headerStyle.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.VerticalContentAlignmentProperty, VerticalAlignment.Center));
                
                // マウスオーバー時のトリガー
                var hoverTrigger = new System.Windows.Trigger
                {
                    Property = DataGridColumnHeader.IsMouseOverProperty,
                    Value = true
                };
                hoverTrigger.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.BackgroundProperty, new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(238, 238, 238))));
                headerStyle.Triggers.Add(hoverTrigger);
                
                column.HeaderStyle = headerStyle;

                dataGrid.Columns.Add(column);
            }
        }

        /// <summary>
        /// 最小表示モードの列を生成
        /// </summary>
        private void UpdateMinimalViewColumns(SimpleExcelViewViewModel viewModel, DataGrid dataGrid)
        {
            if (viewModel.ColumnHeaders.Count == 0)
            {
                return;
            }

            // 最小表示で表示する列の順序: A, F, Y, C, M, AK, AO, AQ
            var minimalColumnIndices = new[] { 0, 2, 11, 1, 5, 17, 19, 20 }; // A, F, Y, C, M, AK, AO, AQ
            var minimalColumnPropertyNames = new[] { "ColumnA", "ColumnF", "ColumnY", "ColumnC", "ColumnM", "ColumnAK", "ColumnAO", "ColumnAQ" };
            // 日付列のインデックス（Y, AK, AO, AQ）
            var dateColumnIndices = new[] { 2, 5, 6, 7 }; // Y, AK, AO, AQのインデックス

            for (int i = 0; i < minimalColumnIndices.Length; i++)
            {
                var columnIndex = minimalColumnIndices[i];
                if (columnIndex >= viewModel.ColumnHeaders.Count)
                {
                    continue;
                }

                var headerName = viewModel.ColumnHeaders[columnIndex];
                var propertyName = minimalColumnPropertyNames[i];
                var isDateColumn = dateColumnIndices.Contains(i);

                // MinimalRowDataから値を取得するBinding
                var binding = new Binding(propertyName)
                {
                    Mode = BindingMode.OneWay
                };

                // DataGridTextColumnを使用
                var column = new DataGridTextColumn
                {
                    Header = headerName,
                    Binding = binding,
                    Width = new DataGridLength(130)
                };

                // セルスタイルを設定
                var cellStyle = new System.Windows.Style(typeof(DataGridCell));
                
                // 日付列の場合は背景色を設定
                if (isDateColumn)
                {
                    cellStyle.Setters.Add(new System.Windows.Setter(DataGridCell.BackgroundProperty, new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(232, 245, 233)))); // 薄い緑
                }
                else
                {
                    cellStyle.Setters.Add(new System.Windows.Setter(DataGridCell.BackgroundProperty, new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.Transparent)));
                }
                
                cellStyle.Setters.Add(new System.Windows.Setter(DataGridCell.ForegroundProperty, new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(33, 33, 33))));
                cellStyle.Setters.Add(new System.Windows.Setter(DataGridCell.BorderBrushProperty, new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.Transparent)));
                cellStyle.Setters.Add(new System.Windows.Setter(DataGridCell.BorderThicknessProperty, new Thickness(0)));
                cellStyle.Setters.Add(new System.Windows.Setter(DataGridCell.PaddingProperty, new Thickness(8, 6, 8, 6)));
                cellStyle.Setters.Add(new System.Windows.Setter(DataGridCell.VerticalAlignmentProperty, VerticalAlignment.Center));
                cellStyle.Setters.Add(new System.Windows.Setter(DataGridCell.FontSizeProperty, 12.0));
                cellStyle.Setters.Add(new System.Windows.Setter(DataGridCell.FontFamilyProperty, new System.Windows.Media.FontFamily("Segoe UI")));
                
                // 選択時のトリガーを追加
                var selectedTrigger = new System.Windows.Trigger
                {
                    Property = DataGridCell.IsSelectedProperty,
                    Value = true
                };
                selectedTrigger.Setters.Add(new System.Windows.Setter(DataGridCell.ForegroundProperty, new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(33, 33, 33))));
                cellStyle.Triggers.Add(selectedTrigger);
                
                column.CellStyle = cellStyle;

                // ヘッダースタイルを設定
                var headerStyle = new System.Windows.Style(typeof(DataGridColumnHeader));
                headerStyle.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.BackgroundProperty, new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 245, 245))));
                headerStyle.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.ForegroundProperty, new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(66, 66, 66))));
                headerStyle.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.FontWeightProperty, System.Windows.FontWeights.SemiBold));
                headerStyle.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.FontSizeProperty, 12.0));
                headerStyle.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.FontFamilyProperty, new System.Windows.Media.FontFamily("Segoe UI")));
                headerStyle.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.BorderBrushProperty, new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(224, 224, 224))));
                headerStyle.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.BorderThicknessProperty, new Thickness(0, 0, 1, 2)));
                headerStyle.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.PaddingProperty, new Thickness(8, 8, 8, 8)));
                headerStyle.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
                headerStyle.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.VerticalContentAlignmentProperty, VerticalAlignment.Center));
                
                // マウスオーバー時のトリガー
                var hoverTrigger = new System.Windows.Trigger
                {
                    Property = DataGridColumnHeader.IsMouseOverProperty,
                    Value = true
                };
                hoverTrigger.Setters.Add(new System.Windows.Setter(DataGridColumnHeader.BackgroundProperty, new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(238, 238, 238))));
                headerStyle.Triggers.Add(hoverTrigger);
                
                column.HeaderStyle = headerStyle;

                dataGrid.Columns.Add(column);
            }
        }

        /// <summary>
        /// 列更新後にスクロール位置をリセット
        /// </summary>
        private void ResetScrollPosition(DataGrid dataGrid)
        {
            if (dataGrid.Items.Count > 0 && dataGrid.Columns.Count > 0)
            {
                dataGrid.ScrollIntoView(dataGrid.Items[0], dataGrid.Columns[0]);
            }
        }

        private System.DateTime _lastClickTime = System.DateTime.MinValue;
        private const int DoubleClickDelay = 300; // ミリ秒

        /// <summary>
        /// グループヘッダーのマウスクリックイベントハンドラー（ダブルクリック検出）
        /// </summary>
        private void GroupHeader_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is Border border)
            {
                var currentTime = System.DateTime.Now;
                var timeSinceLastClick = (currentTime - _lastClickTime).TotalMilliseconds;

                if (timeSinceLastClick < DoubleClickDelay && _lastClickedBorder == border)
                {
                    // ダブルクリック検出
                    var expander = FindVisualParent<System.Windows.Controls.Expander>(border);
                    if (expander != null)
                    {
                        expander.IsExpanded = !expander.IsExpanded;
                        e.Handled = true;
                    }
                    _lastClickTime = System.DateTime.MinValue;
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

        private Border? _lastClickedBorder;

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

        /// <summary>
        /// ウィンドウの位置を調整（画面外に出ないようにする）
        /// </summary>
        private void AdjustWindowPosition()
        {
            // 画面のサイズを取得
            var screenWidth = SystemParameters.PrimaryScreenWidth;
            var screenHeight = SystemParameters.PrimaryScreenHeight;

            // ウィンドウのサイズを取得
            var windowWidth = ActualWidth > 0 ? ActualWidth : Width;
            var windowHeight = ActualHeight > 0 ? ActualHeight : Height;

            // 現在の位置を取得
            var left = Left;
            var top = Top;

            // 左側が画面外に出ている場合は調整
            if (left < 0)
            {
                Left = 0;
            }

            // 右側が画面外に出ている場合は調整
            if (left + windowWidth > screenWidth)
            {
                Left = screenWidth - windowWidth;
                // それでも左側が画面外に出る場合は、左端に配置
                if (Left < 0)
                {
                    Left = 0;
                }
            }

            // 上側が画面外に出ている場合は調整
            if (top < 0)
            {
                Top = 0;
            }

            // 下側が画面外に出ている場合は調整
            if (top + windowHeight > screenHeight)
            {
                Top = screenHeight - windowHeight;
                // それでも上側が画面外に出る場合は、上端に配置
                if (Top < 0)
                {
                    Top = 0;
                }
            }
        }
    }
}

