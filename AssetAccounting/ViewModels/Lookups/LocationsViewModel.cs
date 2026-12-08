using AssetAccounting.Core;
using AssetAccounting.Models;
using AssetAccounting.Security;
using AssetAccounting.Services.Assets;
using AssetAccounting.Services.UI;
using System.Collections.ObjectModel;

namespace AssetAccounting.ViewModels.Lookups
{
    public sealed class LocationsViewModel : BaseViewModel, IDisposable
    {
        private bool _disposed;
        private readonly AssetLookupService _lookupService;
        private readonly IDialogService _dialogService;

        private Location? _selectedLocation;
        private string _name = string.Empty;
        private string? _statusMessage;

        public ObservableCollection<Location> Locations { get; } = [];

        public Location? SelectedLocation
        {
            get => _selectedLocation;
            set
            {
                if (_selectedLocation != value)
                {
                    _selectedLocation = value;
                    OnPropertyChanged(nameof(SelectedLocation));
                    LoadEditorFromSelectedLocation();
                    RefreshCommands();
                }
            }
        }

        public string Name
        {
            get => _name;
            set
            {
                if (_name != value)
                {
                    _name = value;
                    OnPropertyChanged(nameof(Name));
                    RefreshCommands();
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

        public RelayCommand NewLocationCommand { get; }
        public RelayCommand SaveLocationCommand { get; }
        public RelayCommand DeleteLocationCommand { get; }
        public RelayCommand RefreshCommand { get; }

        public LocationsViewModel()
            : this(new AssetLookupService(), new DialogService())
        {
        }

        public LocationsViewModel(AssetLookupService lookupService, IDialogService dialogService)
        {
            _lookupService = lookupService ?? throw new ArgumentNullException(nameof(lookupService));
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));

            NewLocationCommand = new RelayCommand(StartNewLocation, IsCurrentUserAdmin);
            SaveLocationCommand = new RelayCommand(SaveLocation, CanSaveLocation);
            DeleteLocationCommand = new RelayCommand(DeleteLocation, CanDeleteLocation);
            RefreshCommand = new RelayCommand(LoadData);

            CurrentUser.Changed += OnCurrentUserChanged;
            LoadData();
        }

        private static bool IsCurrentUserAdmin() => CurrentUser.IsInRole(RoleNames.Admin);

        private void OnCurrentUserChanged() => RefreshCommands();

        private void RefreshCommands()
        {
            NewLocationCommand.RaiseCanExecuteChanged();
            SaveLocationCommand.RaiseCanExecuteChanged();
            DeleteLocationCommand.RaiseCanExecuteChanged();
        }

        private void LoadData()
        {
            try
            {
                var locations = _lookupService.GetLocations();
                Locations.Clear();
                foreach (var location in locations)
                {
                    Locations.Add(location);
                }

                if (_selectedLocation is not null)
                {
                    _selectedLocation = Locations.FirstOrDefault(l => l.LocationId == _selectedLocation.LocationId);
                    OnPropertyChanged(nameof(SelectedLocation));
                }

                LoadEditorFromSelectedLocation();
                StatusMessage = null;
            }
            catch (Exception ex)
            {
                StatusMessage = $"Помилка завантаження локацій: {ex.Message}";
            }
            finally
            {
                RefreshCommands();
            }
        }

        private void LoadEditorFromSelectedLocation()
        {
            _name = _selectedLocation?.Name ?? string.Empty;
            OnPropertyChanged(nameof(Name));
        }

        private void StartNewLocation()
        {
            SelectedLocation = null;
            Name = string.Empty;
            StatusMessage = null;
        }

        private bool CanSaveLocation() => IsCurrentUserAdmin() && !string.IsNullOrWhiteSpace(Name);

        private void SaveLocation()
        {
            if (!CanSaveLocation())
                return;

            try
            {
                if (_selectedLocation is null)
                {
                    var created = _lookupService.CreateLocation(Name);
                    Locations.Add(created);
                    SelectedLocation = created;
                    StatusMessage = $"Локацію '{created.Name}' створено.";
                }
                else
                {
                    var updated = _lookupService.UpdateLocation(_selectedLocation.LocationId, Name);

                    int index = Locations.IndexOf(_selectedLocation);
                    if (index >= 0)
                    {
                        Locations[index] = updated;
                    }

                    SelectedLocation = updated;
                    StatusMessage = $"Локацію '{updated.Name}' оновлено.";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Помилка збереження локації: {ex.Message}";
            }
            finally
            {
                RefreshCommands();
            }
        }

        private bool CanDeleteLocation() => IsCurrentUserAdmin() && _selectedLocation is not null;

        private void DeleteLocation()
        {
            if (!CanDeleteLocation() || _selectedLocation is null)
                return;

            bool confirm = _dialogService.ShowConfirmation(
                $"Ви дійсно бажаєте видалити локацію '{_selectedLocation.Name}'?",
                "Підтвердження видалення");

            if (!confirm)
                return;

            try
            {
                var locationToDelete = _selectedLocation;
                _lookupService.DeleteLocation(locationToDelete.LocationId);
                Locations.Remove(locationToDelete);
                SelectedLocation = null;
                StatusMessage = $"Локацію '{locationToDelete.Name}' видалено.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Помилка видалення локації: {ex.Message}";
            }
            finally
            {
                RefreshCommands();
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            CurrentUser.Changed -= OnCurrentUserChanged;
            _disposed = true;
        }
    }
}