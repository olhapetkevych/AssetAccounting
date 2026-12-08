using AssetAccounting.Data;
using AssetAccounting.Models;
using AssetAccounting.Services.Administration;

namespace AssetAccounting.Services.Assets
{
    public class AssetService
    {
        private readonly Func<AppDbContext> _contextFactory;
        private readonly LogService _logService;

        // Дозволяє викликати new AssetService() без параметрів у ViewModel
        public AssetService()
            : this(() => new AppDbContextFactory().CreateDbContext([]))
        {
        }

        // Щоб передати свою фабрику або інший спосіб створення контексту
        public AssetService(Func<AppDbContext> contextFactory, LogService? logService = null)
        {
            _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
            _logService = logService ?? new LogService(_contextFactory);
        }

        public List<Asset> GetAllAssets()
        {
            using var context = _contextFactory();
            return [.. context.Assets];
        }

        public void SaveAsset(Asset asset)
        {
            using var context = _contextFactory();

            if (asset.AssetId == 0)
            {
                context.Assets.Add(asset);
                _logService.WriteLog($"Створено актив '{asset.Name}' (Інв№ {asset.InventoryNumber}).");
            }  
            else
            {
                context.Assets.Update(asset);
                _logService.WriteLog($"Оновлено актив '{asset.Name}' (Інв№ {asset.InventoryNumber}).");
            }
                
            context.SaveChanges();
        }

        public void DeleteAsset(Asset asset)
        {
            using var context = _contextFactory();
            context.Assets.Remove(asset);
            _logService.WriteLog($"Видалено актив '{asset.Name}' (Інв№ {asset.InventoryNumber}).");
            context.SaveChanges();
        }
    }
}
