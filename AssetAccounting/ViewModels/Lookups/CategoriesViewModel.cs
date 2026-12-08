using AssetAccounting.Core;
using AssetAccounting.Models;
using AssetAccounting.Security;
using AssetAccounting.Services.Assets;
using AssetAccounting.Services.UI;
using System.Collections.ObjectModel;

namespace AssetAccounting.ViewModels.Lookups
{
    public sealed class CategoriesViewModel : BaseViewModel, IDisposable
    {
        private bool _disposed;
        private readonly AssetLookupService _categoryService;
        private readonly IDialogService _dialogService;

        private AssetCategory? _selectedCategory;
        private string _name = string.Empty;
        private string? _statusMessage;

        public ObservableCollection<AssetCategory> Categories { get; } = [];

        public AssetCategory? SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                if (_selectedCategory != value)
                {
                    _selectedCategory = value;
                    OnPropertyChanged(nameof(SelectedCategory));
                    LoadEditorFromSelectedCategory();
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

        public RelayCommand NewCategoryCommand { get; }
        public RelayCommand SaveCategoryCommand { get; }
        public RelayCommand DeleteCategoryCommand { get; }
        public RelayCommand RefreshCommand { get; }

        public CategoriesViewModel()
            : this(new AssetLookupService(), new DialogService())
        {
        }

        public CategoriesViewModel(AssetLookupService categoryService, IDialogService dialogService)
        {
            _categoryService = categoryService ?? throw new ArgumentNullException(nameof(categoryService));
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));

            NewCategoryCommand = new RelayCommand(StartNewCategory, IsCurrentUserAdmin);
            SaveCategoryCommand = new RelayCommand(SaveCategory, CanSaveCategory);
            DeleteCategoryCommand = new RelayCommand(DeleteCategory, CanDeleteCategory);
            RefreshCommand = new RelayCommand(LoadData);

            CurrentUser.Changed += OnCurrentUserChanged;

            LoadData();
        }

        private static bool IsCurrentUserAdmin() => CurrentUser.IsInRole(RoleNames.Admin);

        private void OnCurrentUserChanged() => RefreshCommands();

        private void RefreshCommands()
        {
            NewCategoryCommand.RaiseCanExecuteChanged();
            SaveCategoryCommand.RaiseCanExecuteChanged();
            DeleteCategoryCommand.RaiseCanExecuteChanged();
        }

        private void LoadData()
        {
            try
            {
                var categories = _categoryService.GetCategories();
                Categories.Clear();
                foreach (var category in categories)
                {
                    Categories.Add(category);
                }

                if (_selectedCategory is not null)
                {
                    _selectedCategory = Categories.FirstOrDefault(c => c.CategoryId == _selectedCategory.CategoryId);
                    OnPropertyChanged(nameof(SelectedCategory));
                }

                LoadEditorFromSelectedCategory();
                StatusMessage = null;
            }
            catch (Exception ex)
            {
                StatusMessage = $"Помилка завантаження категорій: {ex.Message}";
            }
            finally
            {
                RefreshCommands();
            }
        }

        private void LoadEditorFromSelectedCategory()
        {
            _name = _selectedCategory?.Name ?? string.Empty;
            OnPropertyChanged(nameof(Name));
        }

        private void StartNewCategory()
        {
            SelectedCategory = null;
            Name = string.Empty;
            StatusMessage = null;
        }

        private bool CanSaveCategory() => IsCurrentUserAdmin() && !string.IsNullOrWhiteSpace(Name);

        private void SaveCategory()
        {
            if (!CanSaveCategory())
                return;

            try
            {
                if (_selectedCategory is null)
                {
                    var created = _categoryService.CreateCategory(Name);
                    Categories.Add(created);
                    SelectedCategory = created;
                    StatusMessage = $"Категорію '{created.Name}' створено.";
                }
                else
                {
                    var updated = _categoryService.UpdateCategory(_selectedCategory.CategoryId, Name);

                    int index = Categories.IndexOf(_selectedCategory);
                    if (index >= 0)
                    {
                        Categories[index] = updated;
                    }

                    SelectedCategory = updated;
                    StatusMessage = $"Категорію '{updated.Name}' оновлено.";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Помилка збереження: {ex.Message}";
            }
            finally
            {
                RefreshCommands();
            }
        }

        private bool CanDeleteCategory() => IsCurrentUserAdmin() && _selectedCategory is not null;

        private void DeleteCategory()
        {
            if (!CanDeleteCategory() || _selectedCategory is null)
                return;

            bool confirm = _dialogService.ShowConfirmation(
                $"Ви дійсно бажаєте видалити категорію '{_selectedCategory.Name}'?",
                "Підтвердження видалення");

            if (!confirm)
                return;

            try
            {
                var categoryToDelete = _selectedCategory;
                _categoryService.DeleteCategory(categoryToDelete.CategoryId);
                Categories.Remove(categoryToDelete);
                SelectedCategory = null;
                StatusMessage = $"Категорію '{categoryToDelete.Name}' видалено.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Помилка видалення: {ex.Message}";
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