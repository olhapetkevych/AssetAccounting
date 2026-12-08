using AssetAccounting.Core;
using AssetAccounting.Models;
using AssetAccounting.Security;
using AssetAccounting.Services.Administration;
using AssetAccounting.Services.UI;
using System.Collections.ObjectModel;

namespace AssetAccounting.ViewModels.Administration
{
    public sealed class UsersViewModel : BaseViewModel, IDisposable
    {
        private readonly UserManagementService _userService;
        private readonly IDialogService _dialogService;
        private bool _disposed;

        private User? _selectedUser;
        private string _username = string.Empty;
        private string _password = string.Empty;
        private int _selectedRoleId;
        private string? _statusMessage;

        public ObservableCollection<User> Users { get; } = [];
        public ObservableCollection<Role> Roles { get; } = [];

        public User? SelectedUser
        {
            get => _selectedUser;
            set
            {
                if (_selectedUser != value)
                {
                    _selectedUser = value;
                    OnPropertyChanged(nameof(SelectedUser));

                    if (_selectedUser is not null)
                    {
                        Username = _selectedUser.Username;
                        SelectedRoleId = _selectedUser.RoleId;
                        Password = string.Empty;
                    }
                    else
                    {
                        Username = string.Empty;
                        Password = string.Empty;
                        SelectedRoleId = Roles.FirstOrDefault()?.RoleId ?? 0;
                    }

                    RefreshCommands();
                }
            }
        }

        public string Username
        {
            get => _username;
            set
            {
                if (_username != value)
                {
                    _username = value;
                    OnPropertyChanged(nameof(Username));
                    RefreshCommands();
                }
            }
        }

        public string Password
        {
            get => _password;
            set
            {
                if (_password != value)
                {
                    _password = value;
                    OnPropertyChanged(nameof(Password));
                    RefreshCommands();
                }
            }
        }

        public int SelectedRoleId
        {
            get => _selectedRoleId;
            set
            {
                if (_selectedRoleId != value)
                {
                    _selectedRoleId = value;
                    OnPropertyChanged(nameof(SelectedRoleId));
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

        public RelayCommand RefreshCommand { get; }
        public RelayCommand NewUserCommand { get; }
        public RelayCommand SaveUserCommand { get; }
        public RelayCommand DeleteUserCommand { get; }

        public UsersViewModel()
            : this(new UserManagementService(), new DialogService())
        {
        }

        public UsersViewModel(UserManagementService userService, IDialogService dialogService)
        {
            _userService = userService ?? throw new ArgumentNullException(nameof(userService));
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));

            RefreshCommand = new RelayCommand(LoadData, CanManage);
            NewUserCommand = new RelayCommand(StartNewUser, CanManage);
            SaveUserCommand = new RelayCommand(SaveUser, CanSave);
            DeleteUserCommand = new RelayCommand(DeleteUser, CanDelete);

            CurrentUser.Changed += OnCurrentUserChanged;

            if (CanManage())
            {
                LoadData();
            }
            else
            {
                StatusMessage = "Керування користувачами доступне лише адміністратору.";
            }
        }

        private static bool CanManage() => CurrentUser.IsInRole(RoleNames.Admin);

        private bool CanSave()
        {
            if (!CanManage() || string.IsNullOrWhiteSpace(Username) || SelectedRoleId <= 0)
                return false;

            bool isNew = SelectedUser is null || SelectedUser.UserId == 0;
            return !isNew || !string.IsNullOrWhiteSpace(Password);
        }

        private bool CanDelete() =>
            CanManage() && SelectedUser is not null && SelectedUser.UserId > 0;

        private void OnCurrentUserChanged()
        {
            if (!CanManage())
            {
                Users.Clear();
                Roles.Clear();
                SelectedUser = null;
                StatusMessage = "Керування користувачами доступне лише адміністратору.";
            }
            else if (Users.Count == 0 || Roles.Count == 0)
            {
                LoadData();
            }

            RefreshCommands();
        }

        private void RefreshCommands()
        {
            RefreshCommand.RaiseCanExecuteChanged();
            NewUserCommand.RaiseCanExecuteChanged();
            SaveUserCommand.RaiseCanExecuteChanged();
            DeleteUserCommand.RaiseCanExecuteChanged();
        }

        private void LoadData()
        {
            if (!CanManage())
                return;

            try
            {
                int? currentSelectedId = SelectedUser?.UserId;

                Roles.Clear();
                foreach (var role in _userService.GetRoles())
                {
                    Roles.Add(role);
                }

                Users.Clear();
                foreach (var user in _userService.GetUsers())
                {
                    Users.Add(user);
                }

                if (currentSelectedId.HasValue)
                {
                    SelectedUser = Users.FirstOrDefault(u => u.UserId == currentSelectedId.Value);
                }
                else if (SelectedRoleId == 0 && Roles.Count > 0)
                {
                    SelectedRoleId = Roles[0].RoleId;
                }

                StatusMessage = $"Завантажено користувачів: {Users.Count}.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Помилка завантаження користувачів: {ex.Message}";
            }
            finally
            {
                RefreshCommands();
            }
        }

        private void StartNewUser()
        {
            if (!CanManage())
                return;

            SelectedUser = null;
            Username = string.Empty;
            Password = string.Empty;
            SelectedRoleId = Roles.FirstOrDefault()?.RoleId ?? 0;
            StatusMessage = "Створення нового користувача.";
        }

        private void SaveUser()
        {
            if (!CanSave())
                return;

            try
            {
                bool isNew = SelectedUser is null || SelectedUser.UserId == 0;
                User savedUser;

                if (isNew)
                {
                    savedUser = _userService.CreateUser(Username, Password, SelectedRoleId);
                }
                else
                {
                    string? passwordToUpdate = string.IsNullOrWhiteSpace(Password) ? null : Password;
                    savedUser = _userService.UpdateUser(SelectedUser!.UserId, Username, SelectedRoleId, passwordToUpdate);
                }

                Password = string.Empty;
                LoadData();
                SelectedUser = Users.FirstOrDefault(u => u.UserId == savedUser.UserId);

                StatusMessage = isNew
                    ? $"Користувача '{savedUser.Username}' створено."
                    : $"Дані користувача '{savedUser.Username}' оновлено.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Помилка збереження користувача: {ex.Message}";
            }
            finally
            {
                RefreshCommands();
            }
        }

        private void DeleteUser()
        {
            if (!CanDelete() || SelectedUser is null)
                return;

            bool confirm = _dialogService.ShowConfirmation(
                $"Ви дійсно бажаєте видалити користувача '{SelectedUser.Username}'?",
                "Підтвердження видалення");

            if (!confirm)
                return;

            try
            {
                string deletedName = SelectedUser.Username;
                bool isDeletingSelf = SelectedUser.UserId == CurrentUser.User?.UserId;

                _userService.DeleteUser(SelectedUser.UserId);

                SelectedUser = null;
                Username = string.Empty;
                Password = string.Empty;

                if (isDeletingSelf)
                {
                    CurrentUser.Clear();
                    StatusMessage = "Ваш обліковий запис було видалено. Вихід виконано.";
                    return;
                }

                LoadData();
                StatusMessage = $"Користувача '{deletedName}' видалено.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Помилка видалення користувача: {ex.Message}";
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