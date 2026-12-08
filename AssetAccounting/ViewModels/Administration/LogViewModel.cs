using AssetAccounting.Core;
using AssetAccounting.Models;
using AssetAccounting.Security;
using AssetAccounting.Services.Administration;
using AssetAccounting.Services.Reporting;
using AssetAccounting.Services.UI;
using AssetAccounting.ViewModels.Helpers;
using System.Collections.ObjectModel;
using System.Windows;

namespace AssetAccounting.ViewModels.Administration
{
    public sealed class LogViewModel : BaseViewModel, IDisposable
    {
        private readonly LogService _logService;
        private readonly IDialogService _dialogService;

        private string? _statusMessage;
        private bool _disposed;

        private static readonly ExportFormatSpec LogsCsvSpec = new(
            "Експорт журналу змін у CSV",
            "CSV файли (*.csv)|*.csv",
            ".csv",
            "OperationLogs",
            "Експорт CSV",
            "Журнал змін успішно експортовано в CSV.");

        private static readonly ExportFormatSpec LogsExcelSpec = new(
            "Експорт журналу змін в Excel",
            "Excel файли (*.xlsx)|*.xlsx",
            ".xlsx",
            "OperationLogs",
            "Експорт XLSX",
            "Журнал змін успішно експортовано в Excel.");

        public ObservableCollection<LogEntry> Logs { get; } = [];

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

        public bool CanViewLogs =>
            CurrentUser.IsInRole(RoleNames.Admin) || CurrentUser.IsInRole(RoleNames.User);

        public Visibility LogSectionVisibility =>
            CanViewLogs ? Visibility.Visible : Visibility.Collapsed;

        public RelayCommand LoadLogsCommand { get; }
        public RelayCommand ExportCsvCommand { get; }
        public RelayCommand ExportExcelCommand { get; }
        public RelayCommand ClearLogsCommand { get; }

        public LogViewModel()
            : this(new LogService(), new DialogService())
        {
        }

        public LogViewModel(
            LogService logService,
            IDialogService dialogService)
        {
            _logService = logService ?? throw new ArgumentNullException(nameof(logService));
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));

            LoadLogsCommand = new RelayCommand(LoadLogs, CanLoadLogs);
            ExportCsvCommand = new RelayCommand(ExportCsv, CanExportLogs);
            ExportExcelCommand = new RelayCommand(ExportExcel, CanExportLogs);
            ClearLogsCommand = new RelayCommand(ClearLogs, CanClearLogs);

            CurrentUser.Changed += OnCurrentUserChanged;

            if (CanViewLogs)
            {
                LoadLogs();
            }
            else
            {
                StatusMessage = "Журнал змін недоступний для поточної ролі.";
            }
        }

        private static bool IsAdmin() => CurrentUser.IsInRole(RoleNames.Admin);

        private bool CanLoadLogs() => CanViewLogs;

        private bool CanExportLogs() => IsAdmin() && Logs.Count > 0;

        private bool CanClearLogs() => IsAdmin() && Logs.Count > 0;

        private void OnCurrentUserChanged()
        {
            OnPropertyChanged(nameof(CanViewLogs));
            OnPropertyChanged(nameof(LogSectionVisibility));

            if (!CanViewLogs)
            {
                Logs.Clear();
                StatusMessage = "Журнал змін недоступний для поточної ролі.";
            }
            else if (Logs.Count == 0)
            {
                LoadLogs();
            }

            RefreshCommands();
        }

        private void RefreshCommands()
        {
            LoadLogsCommand.RaiseCanExecuteChanged();
            ExportCsvCommand.RaiseCanExecuteChanged();
            ExportExcelCommand.RaiseCanExecuteChanged();
            ClearLogsCommand.RaiseCanExecuteChanged();
        }

        private void LoadLogs()
        {
            if (!CanLoadLogs())
                return;

            try
            {
                Logs.Clear();
                foreach (var entry in _logService.GetLogs())
                {
                    Logs.Add(entry);
                }

                StatusMessage = $"Завантажено записів журналу: {Logs.Count}.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Помилка завантаження журналу: {ex.Message}";
            }
            finally
            {
                RefreshCommands();
            }
        }

        private void ClearLogs()
        {
            if (!CanClearLogs())
                return;

            bool confirm = _dialogService.ShowConfirmation(
                "Ви дійсно бажаєте повністю очистити журнал системних дій? Цю дію неможливо скасувати.",
                "Підтвердження очищення журналу");

            if (!confirm)
                return;

            try
            {
                _logService.ClearLogs();
                Logs.Clear();
                StatusMessage = "Журнал змін очищено.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Помилка очищення журналу: {ex.Message}";
            }
            finally
            {
                RefreshCommands();
            }
        }

        private void ExportCsv() =>
            ExportHelper.Save(_dialogService, CanExportLogs(), LogsCsvSpec,
                              path => ExportService.ExportLogsToCsv(Logs, path), msg => StatusMessage = msg);

        private void ExportExcel()
        {
            ExportHelper.Save(_dialogService, CanExportLogs(), LogsExcelSpec,
                              path => ExportService.ExportLogsToExcel(Logs, path), msg => StatusMessage = msg);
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