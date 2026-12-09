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
    public sealed class AssetsViewModel : BaseViewModel, IDisposable
    {
        private bool _disposed;
        private readonly AssetService _assetService;
        private readonly ReportService _reportService;
        private readonly IDialogService _dialogService;

        private Asset? _selectedAsset;
        private string? _statusMessage;
        private string _searchText = string.Empty;
        private List<Asset> _allAssets = [];

        private static readonly ExportFormatSpec AssetsCsvSpec = new(
            "Експорт звіту в CSV",
            "CSV файли (*.csv)|*.csv",
            ".csv",
            "AssetsReport",
            "Експорт CSV",
            "Звіт успішно експортовано.");

        private static readonly ExportFormatSpec AssetsExcelSpec = new(
            "Експорт звіту в Excel",
            "Excel файли (*.xlsx)|*.xlsx",
            ".xlsx",
            "AssetsReport",
            "Експорт XLSX",
            "Звіт у форматі Excel успішно експортовано.");

        public ObservableCollection<Asset> Assets { get; } = [];
        public ObservableCollection<AssetReportItem> AssetsReport { get; } = [];

        public string SearchText
        {
            get => _searchText;
            set
            {
                if (_searchText != value)
                {
                    _searchText = value;
                    OnPropertyChanged(nameof(SearchText));
                    ApplyFilter();
                }
            }
        }

        public Asset? SelectedAsset
        {
            get => _selectedAsset;
            set
            {
                if (_selectedAsset != value)
                {
                    _selectedAsset = value;
                    OnPropertyChanged(nameof(SelectedAsset));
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

        public RelayCommand NewAssetCommand { get; }
        public RelayCommand SaveAssetCommand { get; }
        public RelayCommand DeleteAssetCommand { get; }

        public RelayCommand LoadAssetsReportCommand { get; }
        public RelayCommand ExportAssetsReportCommand { get; }
        public RelayCommand ExportAssetsReportExcelCommand { get; }
        public RelayCommand RefreshAssetsCommand { get; }

        public AssetsViewModel()
            : this(new AssetService(), new ReportService(), new DialogService())
        {
        }

        public AssetsViewModel(
            AssetService assetService,
            ReportService reportService,
            IDialogService dialogService)
        {
            _assetService = assetService ?? throw new ArgumentNullException(nameof(assetService));
            _reportService = reportService ?? throw new ArgumentNullException(nameof(reportService));
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));

            NewAssetCommand = new RelayCommand(CreateNewAsset, CanCreate);
            SaveAssetCommand = new RelayCommand(SaveAsset, CanSave);
            DeleteAssetCommand = new RelayCommand(DeleteAsset, CanDelete);
            RefreshAssetsCommand = new RelayCommand(() => RefreshAssets(SelectedAsset?.AssetId));

            LoadAssetsReportCommand = new RelayCommand(LoadAssetsReport);
            ExportAssetsReportCommand = new RelayCommand(ExportAssetsReport, CanExportAssetsReport);
            ExportAssetsReportExcelCommand = new RelayCommand(ExportAssetsReportExcel, CanExportAssetsReport);

            CurrentUser.Changed += RefreshCommands;

            RefreshAssets();
        }

        private static bool CanEditAssets() =>
            CurrentUser.IsInRole(RoleNames.Admin) || CurrentUser.IsInRole(RoleNames.User);

        private void RefreshCommands()
        {
            NewAssetCommand.RaiseCanExecuteChanged();
            SaveAssetCommand.RaiseCanExecuteChanged();
            DeleteAssetCommand.RaiseCanExecuteChanged();
            ExportAssetsReportCommand.RaiseCanExecuteChanged();
            ExportAssetsReportExcelCommand.RaiseCanExecuteChanged();
        }

        private static bool CanCreate() => CanEditAssets();

        private void CreateNewAsset()
        {
            if (!CanCreate())
                return;

            SelectedAsset = new Asset
            {
                PurchaseDate = DateTime.Today
            };

            StatusMessage = "Створення нового активу.";
        }

        private void SaveAsset()
        {
            if (SelectedAsset == null || !CanSave())
                return;

            try
            {
                bool isNew = SelectedAsset.AssetId == 0;
                _assetService.SaveAsset(SelectedAsset);
                int savedId = SelectedAsset.AssetId;

                RefreshAssets(savedId);
                RefreshCommands();

                StatusMessage = isNew
                    ? $"Новий актив '{SelectedAsset?.Name}' додано."
                    : $"Зміни для активу '{SelectedAsset?.Name}' збережено.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Помилка збереження активу: {ex.Message}";
            }
        }

        private bool CanSave()
        {
            return CanEditAssets()
                   && SelectedAsset != null
                   && !string.IsNullOrWhiteSpace(SelectedAsset.Name);
        }

        private void DeleteAsset()
        {
            if (SelectedAsset == null || !CanDelete())
                return;

            bool confirm = _dialogService.ShowConfirmation(
                $"Ви дійсно бажаєте видалити актив '{SelectedAsset.Name}' (Інв№ {SelectedAsset.InventoryNumber})?",
                "Підтвердження видалення");

            if (!confirm)
                return;

            try
            {
                string deletedName = SelectedAsset.Name;
                _assetService.DeleteAsset(SelectedAsset);
                SelectedAsset = null;

                RefreshAssets();
                RefreshCommands();

                StatusMessage = $"Актив '{deletedName}' видалено.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Помилка видалення активу: {ex.Message}";
            }
        }

        private bool CanDelete()
        {
            return SelectedAsset != null
                   && CurrentUser.IsInRole(RoleNames.Admin);
        }

        public void RefreshAssets(int? selectAssetId = null)
        {
            _allAssets = _assetService.GetAllAssets();
            ApplyFilter(selectAssetId);
        }

        private void ApplyFilter(int? selectAssetId = null)
        {
            var query = _allAssets.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                string term = SearchText.Trim();
                query = query.Where(a =>
                    (!string.IsNullOrEmpty(a.Name) && a.Name.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(a.InventoryNumber) && a.InventoryNumber.Contains(term, StringComparison.OrdinalIgnoreCase)));
            }

            Assets.Clear();
            foreach (var asset in query)
            {
                Assets.Add(asset);
            }

            if (selectAssetId.HasValue)
            {
                SelectedAsset = Assets.FirstOrDefault(a => a.AssetId == selectAssetId.Value);
            }

            if (AssetsReport.Count > 0)
            {
                LoadAssetsReportItems();
            }
        }

        private void LoadAssetsReport()
        {
            try
            {
                LoadAssetsReportItems();
                StatusMessage = $"Завантажено позицій у звіт: {AssetsReport.Count}.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Помилка формування звіту: {ex.Message}";
            }
        }

        private void LoadAssetsReportItems()
        {
            AssetsReport.Clear();

            foreach (var item in _reportService.GetAssetsReport())
            {
                AssetsReport.Add(item);
            }

            ExportAssetsReportCommand.RaiseCanExecuteChanged();
            ExportAssetsReportExcelCommand.RaiseCanExecuteChanged();
        }

        private bool CanExportAssetsReport() => AssetsReport.Count > 0;

        private void ExportAssetsReport() =>
            ExportHelper.Save(
                _dialogService,
                CanExportAssetsReport(),
                AssetsCsvSpec,
                path => ExportService.ExportAssetsToCsv(AssetsReport, path),
                msg => StatusMessage = msg);

        private void ExportAssetsReportExcel() =>
            ExportHelper.Save(
                _dialogService,
                CanExportAssetsReport(),
                AssetsExcelSpec,
                path => ExportService.ExportAssetsToExcel(AssetsReport, path),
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