using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Yellow.Models
{
    /// <summary>
    /// 作業進捗状況
    /// </summary>
    public enum ProgressState
    {
        /// <summary>
        /// 未着手
        /// </summary>
        NotStarted,

        /// <summary>
        /// 中断
        /// </summary>
        Suspended,

        /// <summary>
        /// 完了
        /// </summary>
        Completed,

        /// <summary>
        /// 不要
        /// </summary>
        NotRequired
    }

    /// <summary>
    /// 作業進捗データ
    /// </summary>
    public class ProgressStatus : INotifyPropertyChanged
    {
        private ProgressState _processingDrawing = ProgressState.NotStarted;
        private ProgressState _materialProcessing = ProgressState.NotStarted;
        private ProgressState _panelAssembly = ProgressState.NotStarted;
        private ProgressState _panelWork = ProgressState.NotStarted;
        private ProgressState _grounding = ProgressState.NotStarted;

        /// <summary>
        /// 進捗キー（列A + "_" + 列Fの実際の値）
        /// </summary>
        public string ProgressKey { get; set; } = string.Empty;

        /// <summary>
        /// グループキー（列A + "_" + 列Fのパターン）
        /// </summary>
        public string GroupKey { get; set; } = string.Empty;

        /// <summary>
        /// 列Aの値
        /// </summary>
        public string ColumnA { get; set; } = string.Empty;

        /// <summary>
        /// 列Fの実際の値（品号）
        /// </summary>
        public string ColumnF { get; set; } = string.Empty;

        /// <summary>
        /// 列Fのパターン（表示用）
        /// </summary>
        public string ColumnFPattern { get; set; } = string.Empty;

        /// <summary>
        /// 加工図の進捗状況
        /// </summary>
        public ProgressState ProcessingDrawing
        {
            get => _processingDrawing;
            set
            {
                if (_processingDrawing != value)
                {
                    _processingDrawing = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsCompleted));
                    // 加工図を「不要」にした場合、後続タスクも条件に応じて「不要」にする
                    if (value == ProgressState.NotRequired)
                    {
                        PropagateNotRequiredFromProcessingDrawing();
                    }
                    // 加工図の変更時は自動完了ロジックを適用しない（他のタスクから呼ばれる場合のみ）
                }
            }
        }

        /// <summary>
        /// 材料加工の進捗状況
        /// </summary>
        public ProgressState MaterialProcessing
        {
            get => _materialProcessing;
            set
            {
                if (_materialProcessing != value)
                {
                    _materialProcessing = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsCompleted));
                    ApplyAutoCompletion();
                }
            }
        }

        /// <summary>
        /// パネル組付の進捗状況
        /// </summary>
        public ProgressState PanelAssembly
        {
            get => _panelAssembly;
            set
            {
                if (_panelAssembly != value)
                {
                    _panelAssembly = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsCompleted));
                    ApplyAutoCompletion();
                }
            }
        }

        /// <summary>
        /// 盤内作業の進捗状況
        /// </summary>
        public ProgressState PanelWork
        {
            get => _panelWork;
            set
            {
                if (_panelWork != value)
                {
                    _panelWork = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsCompleted));
                    ApplyAutoCompletion();
                }
            }
        }

        /// <summary>
        /// アースの進捗状況
        /// </summary>
        public ProgressState Grounding
        {
            get => _grounding;
            set
            {
                if (_grounding != value)
                {
                    _grounding = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsCompleted));
                    ApplyAutoCompletion();
                }
            }
        }

        /// <summary>
        /// この品号が完成しているかどうか
        /// すべての作業が「完了」または「不要」の場合にtrue
        /// </summary>
        public bool IsCompleted => 
            (ProcessingDrawing == ProgressState.Completed || ProcessingDrawing == ProgressState.NotRequired) &&
            (MaterialProcessing == ProgressState.Completed || MaterialProcessing == ProgressState.NotRequired) &&
            (PanelAssembly == ProgressState.Completed || PanelAssembly == ProgressState.NotRequired) &&
            (PanelWork == ProgressState.Completed || PanelWork == ProgressState.NotRequired) &&
            (Grounding == ProgressState.Completed || Grounding == ProgressState.NotRequired);

        private bool _isApplyingAutoCompletion = false;

        /// <summary>
        /// 自動完了ロジックを適用
        /// 後続のタスクが完了で、前のタスクが未着手または中断の場合、前のタスクも完了にする
        /// </summary>
        private void ApplyAutoCompletion()
        {
            // 無限ループを防ぐ
            if (_isApplyingAutoCompletion)
            {
                return;
            }

            _isApplyingAutoCompletion = true;

            try
            {
                // 材料加工が完了で、加工図が未着手または中断の場合
                if (MaterialProcessing == ProgressState.Completed &&
                    (ProcessingDrawing == ProgressState.NotStarted || ProcessingDrawing == ProgressState.Suspended))
                {
                    // setterを呼び出すが、setter内でApplyAutoCompletion()が呼ばれないようにする
                    SetProcessingDrawingWithoutAutoCompletion(ProgressState.Completed);
                }

                // パネル組付が完了で、加工図または材料加工が未着手または中断の場合
                if (PanelAssembly == ProgressState.Completed)
                {
                    if (ProcessingDrawing == ProgressState.NotStarted || ProcessingDrawing == ProgressState.Suspended)
                    {
                        SetProcessingDrawingWithoutAutoCompletion(ProgressState.Completed);
                    }
                    if (MaterialProcessing == ProgressState.NotStarted || MaterialProcessing == ProgressState.Suspended)
                    {
                        SetMaterialProcessingWithoutAutoCompletion(ProgressState.Completed);
                    }
                }

                // 盤内作業が完了で、加工図、材料加工、パネル組付が未着手または中断の場合
                if (PanelWork == ProgressState.Completed)
                {
                    if (ProcessingDrawing == ProgressState.NotStarted || ProcessingDrawing == ProgressState.Suspended)
                    {
                        SetProcessingDrawingWithoutAutoCompletion(ProgressState.Completed);
                    }
                    if (MaterialProcessing == ProgressState.NotStarted || MaterialProcessing == ProgressState.Suspended)
                    {
                        SetMaterialProcessingWithoutAutoCompletion(ProgressState.Completed);
                    }
                    if (PanelAssembly == ProgressState.NotStarted || PanelAssembly == ProgressState.Suspended)
                    {
                        SetPanelAssemblyWithoutAutoCompletion(ProgressState.Completed);
                    }
                }

            }
            finally
            {
                _isApplyingAutoCompletion = false;
            }
        }

        /// <summary>
        /// 加工図を設定（自動完了ロジックを適用しない）
        /// </summary>
        private void SetProcessingDrawingWithoutAutoCompletion(ProgressState value)
        {
            if (_processingDrawing != value)
            {
                _processingDrawing = value;
                OnPropertyChanged(nameof(ProcessingDrawing));
                OnPropertyChanged(nameof(IsCompleted));
                // ComboBoxの更新を確実にするため、プロパティのsetterを呼び出す
                // ただし、setter内でApplyAutoCompletion()が呼ばれないようにする
            }
        }

        /// <summary>
        /// 材料加工を設定（自動完了ロジックを適用しない）
        /// </summary>
        private void SetMaterialProcessingWithoutAutoCompletion(ProgressState value)
        {
            if (_materialProcessing != value)
            {
                _materialProcessing = value;
                OnPropertyChanged(nameof(MaterialProcessing));
                OnPropertyChanged(nameof(IsCompleted));
            }
        }

        /// <summary>
        /// パネル組付を設定（自動完了ロジックを適用しない）
        /// </summary>
        private void SetPanelAssemblyWithoutAutoCompletion(ProgressState value)
        {
            if (_panelAssembly != value)
            {
                _panelAssembly = value;
                OnPropertyChanged(nameof(PanelAssembly));
                OnPropertyChanged(nameof(IsCompleted));
            }
        }

        /// <summary>
        /// 盤内作業を設定（自動完了ロジックを適用しない）
        /// </summary>
        private void SetPanelWorkWithoutAutoCompletion(ProgressState value)
        {
            if (_panelWork != value)
            {
                _panelWork = value;
                OnPropertyChanged(nameof(PanelWork));
                OnPropertyChanged(nameof(IsCompleted));
            }
        }

        /// <summary>
        /// 加工図を「不要」にした際に、条件を満たす後続タスクも「不要」にする
        /// </summary>
        private void PropagateNotRequiredFromProcessingDrawing()
        {
            if (MaterialProcessing == ProgressState.NotStarted || MaterialProcessing == ProgressState.Suspended)
            {
                SetMaterialProcessingWithoutAutoCompletion(ProgressState.NotRequired);
            }

            if (PanelAssembly == ProgressState.NotStarted || PanelAssembly == ProgressState.Suspended)
            {
                SetPanelAssemblyWithoutAutoCompletion(ProgressState.NotRequired);
            }

            if (PanelWork == ProgressState.NotStarted || PanelWork == ProgressState.Suspended)
            {
                SetPanelWorkWithoutAutoCompletion(ProgressState.NotRequired);
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}

