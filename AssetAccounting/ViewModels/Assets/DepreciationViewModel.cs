using AssetAccounting.Core;
using AssetAccounting.DTO;
using AssetAccounting.Models;
using AssetAccounting.Security;
using AssetAccounting.Services.Assets;
using AssetAccounting.Services.Reporting;
using AssetAccounting.Services.UI;
using AssetAccounting.ViewModels.Helpers;
using System.Collections.ObjectModel;

namespace AssetAccounting.ViewModels.Assets
{
    public sealed class DepreciationViewModel : BaseViewModel, IDisposable
    {
        private bool _disposed;
        private readonly IDialogService _dialogService;
        private string? _statusMessage;

        private static readonly ExportFormatSpec DepreciationCsvSpec = new(
            "Експорт графіка амортизації в CSV",
            "CSV файли (*.csv)|*.csv",
            ".csv",
            "DepreciationSchedule",
            "Експорт CSV",
            "Графік амортизації успішно експортовано в CSV.");

        private static readonly ExportFormatSpec DepreciationExcelSpec = new(
            "Експорт графіка амортизації в Excel",
            "Excel файли (*.xlsx)|*.xlsx",
            ".xlsx",
            "DepreciationSchedule",
            "Експорт XLSX",
            "Графік амортизації успішно експортовано в Excel.");

        public DepreciationParameters Parameters { get; }
        public ObservableCollection<DepreciationRecord> Schedule { get; }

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

        public RelayCommand CalculateCommand { get; }
        public RelayCommand ExportCsvCommand { get; }
        public RelayCommand ExportExcelCommand { get; }

        public DepreciationViewModel()
            : this(new DialogService())
        {
        }

        public DepreciationViewModel(IDialogService dialogService)
        {
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));

            Parameters = new DepreciationParameters
            {
                StartDate = DateTime.Today
            };

            Schedule = [];

            CalculateCommand = new RelayCommand(Calculate, CanCalculate);
            ExportCsvCommand = new RelayCommand(ExportCsv, CanExport);
            ExportExcelCommand = new RelayCommand(ExportExcel, CanExport);

            CurrentUser.Changed += RefreshCommands;
        }

        private static bool CanCalculate() =>
            CurrentUser.IsInRole(RoleNames.Admin) || CurrentUser.IsInRole(RoleNames.User);

        private bool CanExport() => Schedule.Count > 0;

        private void RefreshCommands()
        {
            CalculateCommand.RaiseCanExecuteChanged();
            ExportCsvCommand.RaiseCanExecuteChanged();
            ExportExcelCommand.RaiseCanExecuteChanged();
        }

        private void Calculate()
        {
            if (!CanCalculate())
                return;

            try
            {
                Schedule.Clear();

                var records = DepreciationService.CalculateStraightLine(Parameters);
                foreach (var r in records)
                {
                    Schedule.Add(r);
                }

                StatusMessage = null;
            }
            catch (Exception ex)
            {
                StatusMessage = $"Помилка розрахунку: {ex.Message}";
            }
            finally
            {
                RefreshCommands();
            }
        }

        private void ExportCsv() =>
            ExportHelper.Save(
                _dialogService,
                CanExport(),
                DepreciationCsvSpec,
                path => ExportService.ExportDepreciationToCsv(Schedule, path),
                msg => StatusMessage = msg);

        private void ExportExcel() =>
            ExportHelper.Save(
                _dialogService,
                CanExport(),
                DepreciationExcelSpec,
                path => ExportService.ExportDepreciationToExcel(Schedule, path),
                msg => StatusMessage = msg);

        public void Dispose()
        {
            if (_disposed)
                return;

            CurrentUser.Changed -= RefreshCommands;
            _disposed = true;
        }
    }
}