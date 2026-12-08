using AssetAccounting.Core;
using AssetAccounting.Models;
using AssetAccounting.Security;
using AssetAccounting.Services.Assets;
using AssetAccounting.Services.UI;
using System.Collections.ObjectModel;

namespace AssetAccounting.ViewModels.Assets
{
    public sealed class AssetOperationsViewModel : BaseViewModel, IDisposable
    {
        private bool _disposed;
        private readonly AssetOperationService _service;
        private readonly IDialogService _dialogService;

        private decimal _newValue;
        private Location? _selectedLocation;
        private string? _comment;
        private string? _statusMessage;

        public Asset SelectedAsset { get; }

        public ObservableCollection<Location> Locations { get; }

        public decimal NewValue
        {
            get => _newValue;
            set
            {
                if (_newValue != value)
                {
                    _newValue = value;
                    OnPropertyChanged(nameof(NewValue));
                }
            }
        }

        public Location? SelectedLocation
        {
            get => _selectedLocation;
            set
            {
                if (_selectedLocation != value)
                {
                    _selectedLocation = value;
                    OnPropertyChanged(nameof(SelectedLocation));
                    TransferCommand.RaiseCanExecuteChanged();
                }
            }
        }

        public string? Comment
        {
            get => _comment;
            set
            {
                if (_comment != value)
                {
                    _comment = value;
                    OnPropertyChanged(nameof(Comment));
                }
            }
        }

        public string? StatusMessage
        {
            get => _statusMessage;
            set
            {
                if (_statusMessage != value)
                {
                    _statusMessage = value;
                    OnPropertyChanged(nameof(StatusMessage));
                }
            }
        }

        public RelayCommand RevaluateCommand { get; }
        public RelayCommand TransferCommand { get; }
        public RelayCommand WriteOffCommand { get; }

        public AssetOperationsViewModel(Asset asset)
            : this(asset, new AssetOperationService(), new DialogService())
        {
        }

        public AssetOperationsViewModel(Asset asset, AssetOperationService service, IDialogService dialogService)
        {
            SelectedAsset = asset ?? throw new ArgumentNullException(nameof(asset));
            _service = service ?? throw new ArgumentNullException(nameof(service));
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));

            _newValue = SelectedAsset.PurchaseValue;

            var locationList = _service.GetLocations();
            Locations = new ObservableCollection<Location>(locationList);
            _selectedLocation = Locations.FirstOrDefault(l => l.LocationId == SelectedAsset.LocationId)
                                ?? Locations.FirstOrDefault();

            RevaluateCommand = new RelayCommand(Revaluate, CanRevaluate);
            TransferCommand = new RelayCommand(Transfer, CanTransfer);
            WriteOffCommand = new RelayCommand(WriteOff, CanWriteOff);

            CurrentUser.Changed += RefreshCommands;
        }

        private static bool CanPerformAssetOperations() =>
            CurrentUser.IsInRole(RoleNames.Admin) || CurrentUser.IsInRole(RoleNames.User);

        private bool CanRevaluate() =>
            CanPerformAssetOperations() && !SelectedAsset.IsWrittenOff;

        private bool CanTransfer() =>
            CanPerformAssetOperations() && !SelectedAsset.IsWrittenOff && SelectedLocation != null;

        private bool CanWriteOff() =>
            CanPerformAssetOperations() && !SelectedAsset.IsWrittenOff;

        private void RefreshCommands()
        {
            RevaluateCommand.RaiseCanExecuteChanged();
            TransferCommand.RaiseCanExecuteChanged();
            WriteOffCommand.RaiseCanExecuteChanged();
        }

        private void ExecuteOperation(Action operation, string successMessage, string errorPrefix)
        {
            try
            {
                operation();
                // Оновлюємо всі прив'язані властивості SelectedAsset у WPF
                OnPropertyChanged(string.Empty);
                RefreshCommands();
                StatusMessage = successMessage;
                Comment = string.Empty;
            }
            catch (Exception ex)
            {
                StatusMessage = $"{errorPrefix}: {ex.Message}";
            }
        }

        private void Revaluate()
        {
            if (!CanRevaluate())
                return;

            ExecuteOperation(
                () => _service.RevaluateAsset(SelectedAsset, NewValue, Comment),
                "Переоцінку виконано успішно.",
                "Помилка переоцінки");
        }

        private void Transfer()
        {
            if (!CanTransfer())
                return;

            if (SelectedLocation == null)
            {
                StatusMessage = "Оберіть локацію для переміщення.";
                return;
            }

            ExecuteOperation(
                () => _service.TransferAsset(SelectedAsset, SelectedLocation, Comment),
                "Переміщення виконано успішно.",
                "Помилка переміщення");
        }

        private void WriteOff()
        {
            if (!CanWriteOff())
                return;

            bool confirm = _dialogService.ShowConfirmation(
                $"Ви дійсно бажаєте списати актив '{SelectedAsset.Name}' (Інв№ {SelectedAsset.InventoryNumber})? Цю дію неможливо скасувати.",
                "Підтвердження списання активу");

            if (!confirm)
                return;

            ExecuteOperation(
                () => _service.WriteOffAsset(SelectedAsset, Comment),
                "Актив успішно списано.",
                "Помилка списання");
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            CurrentUser.Changed -= RefreshCommands;
            _disposed = true;
        }
    }
}