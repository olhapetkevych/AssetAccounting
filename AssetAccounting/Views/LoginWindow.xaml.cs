using System;
using System.Windows;
using System.Windows.Controls;
using AssetAccounting.ViewModels;

namespace AssetAccounting.Views
{
    public partial class LoginWindow : Window
    {
        private bool _isUpdatingPassword;

        public LoginWindow()
        {
            InitializeComponent();

            // Автоматичне керування підписками при зміні DataContext
            DataContextChanged += OnDataContextChanged;

            Loaded += (_, _) => UsernameTextBox.Focus();
            Closed += (_, _) =>
            {
                if (DataContext is LoginViewModel vm)
                {
                    DetachViewModelEvents(vm);
                    vm.Dispose();
                }
            };
        }

        public LoginWindow(LoginViewModel viewModel)
            : this()
        {
            DataContext = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.OldValue is LoginViewModel oldVm)
            {
                DetachViewModelEvents(oldVm);
            }

            if (e.NewValue is LoginViewModel newVm)
            {
                AttachViewModelEvents(newVm);
            }
        }

        private void AttachViewModelEvents(LoginViewModel vm)
        {
            vm.RequestClose += OnRequestClose;
            vm.PropertyChanged += OnViewModelPropertyChanged;
        }

        private void DetachViewModelEvents(LoginViewModel vm)
        {
            vm.RequestClose -= OnRequestClose;
            vm.PropertyChanged -= OnViewModelPropertyChanged;
        }

        private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(LoginViewModel.Password) || DataContext is not LoginViewModel vm)
                return;

            if (_isUpdatingPassword)
                return;

            _isUpdatingPassword = true;
            try
            {
                if (PasswordBox.Password != vm.Password)
                    PasswordBox.Password = vm.Password;
            }
            finally
            {
                _isUpdatingPassword = false;
            }
        }

        private void PasswordBox_OnPasswordChanged(object sender, RoutedEventArgs e)
        {
            if (_isUpdatingPassword || DataContext is not LoginViewModel vm)
                return;

            _isUpdatingPassword = true;
            try
            {
                vm.Password = PasswordBox.Password;
            }
            finally
            {
                _isUpdatingPassword = false;
            }
        }

        private void OnRequestClose(bool dialogResult)
        {
            DialogResult = dialogResult;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}