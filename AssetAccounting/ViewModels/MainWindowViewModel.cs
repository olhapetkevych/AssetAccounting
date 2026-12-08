using AssetAccounting.Core;
using AssetAccounting.Security;
using AssetAccounting.ViewModels.Administration;
using AssetAccounting.ViewModels.Assets;
using AssetAccounting.ViewModels.Lookups;
using System.Windows;
using System.Windows.Input;

namespace AssetAccounting.ViewModels
{
    public sealed class MainWindowViewModel : BaseViewModel, IDisposable
    {
        private AssetsWorkspaceViewModel? _assetsWorkspace;
        private UsersViewModel? _usersViewModel;
        private CategoriesViewModel? _categoriesViewModel;
        private LocationsViewModel? _locationsViewModel;
        private LogViewModel? _logViewModel;

        private object? _currentSection;
        private string _activeSectionKey = "Assets";
        private bool _disposed;

        public object? CurrentSection
        {
            get => _currentSection;
            set
            {
                if (!ReferenceEquals(_currentSection, value))
                {
                    _currentSection = value;
                    OnPropertyChanged(nameof(CurrentSection));
                }
            }
        }

        public string CurrentUserLabel =>
            CurrentUser.User is null
                ? $"Гість ({RoleNames.Viewer})"
                : $"{CurrentUser.User.Username} ({CurrentUser.User.Role?.Name ?? RoleNames.User})";

        public bool CanManageUsers => CurrentUser.IsInRole(RoleNames.Admin);
        public bool CanManageCategories => CurrentUser.IsInRole(RoleNames.Admin);
        public bool CanManageLocations => CurrentUser.IsInRole(RoleNames.Admin);
        public bool CanManageLog => CurrentUser.IsInRole(RoleNames.Admin) || CurrentUser.IsInRole(RoleNames.User);
        public bool CanLogout => CurrentUser.User is not null;

        public ICommand ShowAssetsCommand { get; }
        public ICommand ShowUsersCommand { get; }
        public ICommand ShowCategoriesCommand { get; }
        public ICommand ShowLocationsCommand { get; }
        public ICommand ShowLogCommand { get; }
        public ICommand OpenLoginCommand { get; }
        public ICommand LogoutCommand { get; }

        public MainWindowViewModel()
        {
            ShowAssetsCommand = new RelayCommand(() => NavigateTo("Assets"));
            ShowUsersCommand = new RelayCommand(() => NavigateTo("Users"), () => CanManageUsers);
            ShowCategoriesCommand = new RelayCommand(() => NavigateTo("Categories"), () => CanManageCategories);
            ShowLocationsCommand = new RelayCommand(() => NavigateTo("Locations"), () => CanManageLocations);
            ShowLogCommand = new RelayCommand(() => NavigateTo("OperationLogs"), () => CanManageLog);
            OpenLoginCommand = new RelayCommand(OpenLogin);
            LogoutCommand = new RelayCommand(Logout, () => CanLogout);

            CurrentUser.Changed += OnCurrentUserChanged;
            NavigateTo("Assets");
        }

        private bool CanAccessSection(string sectionKey) => sectionKey switch
        {
            "Users" => CanManageUsers,
            "Categories" => CanManageCategories,
            "Locations" => CanManageLocations,
            "OperationLogs" => CanManageLog,
            _ => true
        };

        private void NavigateTo(string sectionKey)
        {
            if (!CanAccessSection(sectionKey))
            {
                sectionKey = "Assets";
            }

            _activeSectionKey = sectionKey;

            CurrentSection = sectionKey switch
            {
                "Users" => _usersViewModel ??= new UsersViewModel(),
                "Categories" => _categoriesViewModel ??= new CategoriesViewModel(),
                "Locations" => _locationsViewModel ??= new LocationsViewModel(),
                "OperationLogs" => _logViewModel ??= new LogViewModel(),
                _ => _assetsWorkspace ??= new AssetsWorkspaceViewModel()
            };
        }

        private void OpenLogin()
        {
            var previousUser = CurrentUser.User;
            using var vm = new LoginViewModel();

            var dialog = new Views.LoginWindow
            {
                DataContext = vm
            };

            if (Application.Current?.MainWindow != null && !ReferenceEquals(Application.Current.MainWindow, dialog))
            {
                dialog.Owner = Application.Current.MainWindow;
            }

            void OnRequestClose(bool _)
            {
                dialog.Close();
            }

            vm.RequestClose += OnRequestClose;
            try
            {
                dialog.ShowDialog();
            }
            finally
            {
                vm.RequestClose -= OnRequestClose;
            }

            if (!ReferenceEquals(previousUser, CurrentUser.User))
            {
                OnCurrentUserChanged();
            }
        }

        private void Logout()
        {
            CurrentUser.Clear();
        }

        private void OnCurrentUserChanged()
        {
            // Очищаємо підпорядковані ViewModels при зміні сесії, щоб створити їх заново з новими правами
            DisposeSubViewModels();

            OnPropertyChanged(nameof(CurrentUserLabel));
            OnPropertyChanged(nameof(CanManageUsers));
            OnPropertyChanged(nameof(CanManageCategories));
            OnPropertyChanged(nameof(CanManageLocations));
            OnPropertyChanged(nameof(CanManageLog));
            OnPropertyChanged(nameof(CanLogout));

            (ShowUsersCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (ShowCategoriesCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (ShowLocationsCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (ShowLogCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (LogoutCommand as RelayCommand)?.RaiseCanExecuteChanged();

            NavigateTo(CanAccessSection(_activeSectionKey) ? _activeSectionKey : "Assets");
        }

        private void DisposeSubViewModels()
        {
            _usersViewModel?.Dispose();
            _usersViewModel = null;

            _categoriesViewModel?.Dispose();
            _categoriesViewModel = null;

            _locationsViewModel?.Dispose();
            _locationsViewModel = null;

            _logViewModel?.Dispose();
            _logViewModel = null;

            _assetsWorkspace?.Dispose();
            _assetsWorkspace = null;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            CurrentUser.Changed -= OnCurrentUserChanged;
            DisposeSubViewModels();
            _disposed = true;
        }
    }
}