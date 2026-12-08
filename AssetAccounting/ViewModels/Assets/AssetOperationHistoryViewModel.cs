using AssetAccounting.Core;
using AssetAccounting.Models;
using AssetAccounting.Services.Assets;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace AssetAccounting.ViewModels.Assets
{
    public sealed class AssetOperationHistoryViewModel : BaseViewModel, IDisposable
    {
        private bool _disposed;
        private readonly AssetOperationService _service;
        private string? _statusMessage;

        public ObservableCollection<AssetOperation> Operations { get; } = [];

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

        public ICommand RefreshCommand { get; }

        public AssetOperationHistoryViewModel()
            : this(new AssetOperationService())
        {
        }

        public AssetOperationHistoryViewModel(AssetOperationService service)
        {
            _service = service ?? throw new ArgumentNullException(nameof(service));
            RefreshCommand = new RelayCommand(LoadOperations);
            LoadOperations();
        }

        private void LoadOperations()
        {
            try
            {
                var operations = _service.GetOperations();

                Operations.Clear();
                foreach (var item in operations)
                {
                    Operations.Add(item);
                }

                StatusMessage = null;
            }
            catch (Exception ex)
            {
                StatusMessage = $"Помилка завантаження операцій: {ex.Message}";
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
        }
    }
}