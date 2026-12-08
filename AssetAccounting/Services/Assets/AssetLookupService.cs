using AssetAccounting.Data;
using AssetAccounting.Models;
using AssetAccounting.Services.Administration;
using Microsoft.EntityFrameworkCore;

namespace AssetAccounting.Services.Assets
{
    public class AssetLookupService
    {
        private readonly Func<AppDbContext> _contextFactory;
        private readonly LogService _logService;

        public AssetLookupService()
            : this(() => new AppDbContextFactory().CreateDbContext([]))
        {
        }

        public AssetLookupService(Func<AppDbContext> contextFactory, LogService? logService = null)
        {
            _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
            _logService = logService ?? new LogService(_contextFactory);
        }

        // --- Локації ---

        public List<Location> GetLocations()
        {
            using var context = _contextFactory();
            return [.. context.Locations
                .AsNoTracking()
                .OrderBy(l => l.Name)];
        }

        public Location CreateLocation(string name)
        {
            string cleanName = NormalizeName(name, "Вкажіть назву локації.", nameof(name));
            using var context = _contextFactory();

            bool exists = context.Locations
                .Any(l => l.Name.Equals(cleanName, StringComparison.CurrentCultureIgnoreCase));
            if (exists)
                throw new InvalidOperationException($"Локація '{cleanName}' уже існує.");

            var location = new Location { Name = cleanName };
            context.Locations.Add(location);
            _logService.WriteLog(context, $"Додано локацію: {cleanName}");
            context.SaveChanges();

            return location;
        }

        public Location UpdateLocation(int locationId, string name)
        {
            string cleanName = NormalizeName(name, "Вкажіть назву локації.", nameof(name));
            using var context = _contextFactory();

            var dbLocation = context.Locations.FirstOrDefault(l => l.LocationId == locationId)
                ?? throw new InvalidOperationException("Локацію не знайдено.");

            bool duplicateName = context.Locations
                .Any(l => l.LocationId != locationId && l.Name.Equals(cleanName, StringComparison.CurrentCultureIgnoreCase));
            if (duplicateName)
                throw new InvalidOperationException($"Локація '{cleanName}' уже існує.");

            dbLocation.Name = cleanName;
            _logService.WriteLog(context, $"Оновлено локацію: {cleanName}");
            context.SaveChanges();

            return dbLocation;
        }

        public void DeleteLocation(int locationId)
        {
            using var context = _contextFactory();

            var dbLocation = context.Locations.FirstOrDefault(l => l.LocationId == locationId)
                ?? throw new InvalidOperationException("Локацію не знайдено.");

            if (context.Assets.Any(a => a.LocationId == locationId))
                throw new InvalidOperationException(
                    $"Неможливо видалити локацію '{dbLocation.Name}', оскільки до неї прив'язані активи.");

            context.Locations.Remove(dbLocation);
            _logService.WriteLog(context, $"Видалено локацію: {dbLocation.Name}");
            context.SaveChanges();
        }

        // --- Категорії ---

        public List<AssetCategory> GetCategories()
        {
            using var context = _contextFactory();
            return [.. context.AssetCategories
                .AsNoTracking()
                .OrderBy(c => c.Name)];
        }

        public AssetCategory CreateCategory(string name)
        {
            string cleanName = NormalizeName(name, "Вкажіть назву категорії.", nameof(name));
            using var context = _contextFactory();

            bool exists = context.AssetCategories
                .Any(c => c.Name.Equals(cleanName, StringComparison.CurrentCultureIgnoreCase));
            if (exists)
                throw new InvalidOperationException($"Категорія '{cleanName}' уже існує.");

            var category = new AssetCategory { Name = cleanName };
            context.AssetCategories.Add(category);
            _logService.WriteLog(context, $"Додано категорію: {cleanName}");
            context.SaveChanges();

            return category;
        }

        public AssetCategory UpdateCategory(int categoryId, string name)
        {
            string cleanName = NormalizeName(name, "Вкажіть назву категорії.", nameof(name));
            using var context = _contextFactory();

            var dbCategory = context.AssetCategories.FirstOrDefault(c => c.CategoryId == categoryId)
                ?? throw new InvalidOperationException("Категорію не знайдено.");

            bool duplicateName = context.AssetCategories
                .Any(c => c.CategoryId != categoryId && c.Name.Equals(cleanName, StringComparison.CurrentCultureIgnoreCase));
            if (duplicateName)
                throw new InvalidOperationException($"Категорія '{cleanName}' уже існує.");

            dbCategory.Name = cleanName;
            _logService.WriteLog(context, $"Оновлено категорію: {cleanName}");
            context.SaveChanges();

            return dbCategory;
        }

        public void DeleteCategory(int categoryId)
        {
            using var context = _contextFactory();

            var dbCategory = context.AssetCategories.FirstOrDefault(c => c.CategoryId == categoryId)
                ?? throw new InvalidOperationException("Категорію не знайдено.");

            if (context.Assets.Any(a => a.CategoryId == categoryId))
                throw new InvalidOperationException(
                    $"Неможливо видалити категорію '{dbCategory.Name}', оскільки до неї прив'язані активи.");

            context.AssetCategories.Remove(dbCategory);
            _logService.WriteLog(context, $"Видалено категорію: {dbCategory.Name}");
            context.SaveChanges();
        }

        private static string NormalizeName(string name, string emptyMessage, string paramName)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException(emptyMessage, paramName);

            return name.Trim();
        }
    }
}