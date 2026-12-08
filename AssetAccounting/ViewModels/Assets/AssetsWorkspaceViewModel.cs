using AssetAccounting.Core;
using AssetAccounting.Models;
using System.Windows.Input;

namespace AssetAccounting.ViewModels.Assets
{
    public sealed class AssetsWorkspaceViewModel : BaseViewModel, IDisposable
    {
        private object? _currentSubView;
        private Asset? _sharedSelectedAsset;
        private bool _disposed;

        private AssetOperationsViewModel? _activeOperationsVm;

        public AssetsViewModel CatalogVm { get; } = new();
        public AssetOperationHistoryViewModel OperationLogVm { get; } = new();
        public DepreciationViewModel DepreciationVm { get; } = new();

        public Asset? SharedSelectedAsset
        {
            get => _sharedSelectedAsset;
            set
            {
                if (_sharedSelectedAsset != value)
                {
                    _sharedSelectedAsset = value;
                    OnPropertyChanged(nameof(SharedSelectedAsset));
                    OnPropertyChanged(nameof(SelectedAssetSummary));
                }
            }
        }

#pragma warning disable S3358
        public string SelectedAssetSummary =>
            SharedSelectedAsset is null
                ? "Актив не обрано"
                : $"[{SharedSelectedAsset.InventoryNumber}] {SharedSelectedAsset.Name}" +
                  (SharedSelectedAsset.IsWrittenOff ? " (Списаний)" : string.Empty);
#pragma warning restore S3358

        public object? CurrentSubView
        {
            get => _currentSubView;
            set
            {
                if (_currentSubView != value)
                {
                    _currentSubView = value;
                    OnPropertyChanged(nameof(CurrentSubView));
                }
            }
        }

        public ICommand ShowCatalogCommand { get; }
        public ICommand ShowOperationsCommand { get; }
        public ICommand ShowOperationLogCommand { get; }
        public ICommand ShowDepreciationCommand { get; }

        public AssetsWorkspaceViewModel()
        {
            ShowCatalogCommand = new RelayCommand(() =>
            {
                SharedSelectedAsset = CatalogVm.SelectedAsset;
                CatalogVm.RefreshAssetsCommand.Execute(null);
                CurrentSubView = CatalogVm;
            });

            ShowOperationsCommand = new RelayCommand(OpenOperationsSubView, CanOpenOperations);
            ShowOperationLogCommand = new RelayCommand(() =>
            {
                OperationLogVm.RefreshCommand.Execute(null);
                CurrentSubView = OperationLogVm;
            });
            ShowDepreciationCommand = new RelayCommand(() => CurrentSubView = DepreciationVm);

            CatalogVm.PropertyChanged += OnCatalogVmPropertyChanged;

            CurrentSubView = CatalogVm;
        }

        private bool CanOpenOperations() => (CatalogVm.SelectedAsset ?? SharedSelectedAsset) is not null;

        private void OpenOperationsSubView()
        {
            var target = CatalogVm.SelectedAsset ?? SharedSelectedAsset;
            if (target is null)
                return;

            SharedSelectedAsset = target;
            var nextOpsVm = new AssetOperationsViewModel(target);
            SetCurrentSubView(nextOpsVm);
            _activeOperationsVm = nextOpsVm;
        }

        private void OnCatalogVmPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(AssetsViewModel.SelectedAsset))
            {
                SharedSelectedAsset = CatalogVm.SelectedAsset;
                (ShowOperationsCommand as RelayCommand)?.RaiseCanExecuteChanged();
            }
        }

        private void SetCurrentSubView(object? nextView)
        {
            if (ReferenceEquals(_currentSubView, nextView))
                return;

            if (_activeOperationsVm is not null && !ReferenceEquals(_currentSubView, _activeOperationsVm))
            {
                _activeOperationsVm.Dispose();
                _activeOperationsVm = null;
            }

            if (_currentSubView is AssetOperationsViewModel oldOps && !ReferenceEquals(oldOps, nextView))
            {
                oldOps.Dispose();
            }

            CurrentSubView = nextView;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            if (CurrentSubView is IDisposable activeDisposable &&
                !ReferenceEquals(CurrentSubView, CatalogVm) &&
                !ReferenceEquals(CurrentSubView, OperationLogVm) &&
                !ReferenceEquals(CurrentSubView, DepreciationVm))
            {
                activeDisposable.Dispose();
            }

            CatalogVm.PropertyChanged -= OnCatalogVmPropertyChanged;

            CatalogVm.Dispose();
            OperationLogVm.Dispose();
            DepreciationVm.Dispose();
            _disposed = true;
        }
    }
}