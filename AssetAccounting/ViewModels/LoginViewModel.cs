using AssetAccounting.Core;
using AssetAccounting.Security;
using AssetAccounting.Services.Administration;

namespace AssetAccounting.ViewModels
{
    public sealed class LoginViewModel : BaseViewModel, IDisposable
    {
        private bool _disposed;
        private readonly AuthService _authService;
        private string _username = string.Empty;
        private string _password = string.Empty;
        private string? _statusMessage;

        public string CurrentUserDisplay =>
            CurrentUser.User is null
                ? $"Гість ({RoleNames.Viewer})"
                : $"{CurrentUser.User.Username} ({CurrentUser.User.Role?.Name ?? RoleNames.User})";

        public string Username
        {
            get => _username;
            set
            {
                if (_username != value)
                {
                    _username = value;
                    OnPropertyChanged(nameof(Username));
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

        public event Action<bool>? RequestClose;

        public RelayCommand LoginCommand { get; }

        public LoginViewModel()
            : this(new AuthService())
        {
        }

        public LoginViewModel(AuthService authService)
        {
            _authService = authService ?? throw new ArgumentNullException(nameof(authService));

            LoginCommand = new RelayCommand(Login);

            CurrentUser.Changed += OnCurrentUserChanged;
        }

        private void OnCurrentUserChanged()
        {
            OnPropertyChanged(nameof(CurrentUserDisplay));
        }

        private void Login()
        {
            try
            {
                var user = _authService.Login(Username, Password);

                if (user is null)
                {
                    StatusMessage = "Невірний логін або пароль.";
                    return;
                }

                CurrentUser.Set(user);
                Password = string.Empty;
                StatusMessage = $"Вхід виконано: {user.Username} ({user.Role?.Name})";
                RequestClose?.Invoke(true);
            }
            catch (Exception ex)
            {
                StatusMessage = $"Помилка входу: {ex.Message}";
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