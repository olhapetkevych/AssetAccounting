using AssetAccounting.Core;
using AssetAccounting.Data;
using AssetAccounting.Models;
using AssetAccounting.Services.Administration;
using Microsoft.EntityFrameworkCore;

namespace AssetAccounting.Services.Assets
{
    public class AssetOperationService
    {
        private readonly Func<AppDbContext> _contextFactory;
        private readonly LogService _logService;

        public AssetOperationService()
            : this(() => new AppDbContextFactory().CreateDbContext([]))
        {
        }

        public AssetOperationService(Func<AppDbContext> contextFactory, LogService? logService = null)
        {
            _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
            _logService = logService ?? new LogService(_contextFactory);
        }

        public List<AssetOperation> GetOperations()
        {
            using var context = _contextFactory();

            return [.. context.AssetOperations
                .AsNoTracking()
                .Include(o => o.Asset)
                .Include(o => o.OperationType)
                .Include(o => o.FromLocation)
                .Include(o => o.ToLocation)
                .OrderByDescending(o => o.OperationDate)
                .ThenByDescending(o => o.OperationId)];
        }

        public List<Location> GetLocations()
        {
            using var context = _contextFactory();
            return [.. context.Locations
                .AsNoTracking()
                .OrderBy(l => l.Name)];
        }

        private static int GetOperationTypeId(AppDbContext context, string operationTypeName)
        {
            var opType = context.OperationTypes
                .FirstOrDefault(ot => ot.Name == operationTypeName);

            return opType is null
                ? throw new InvalidOperationException(
                    $"Тип операції '{operationTypeName}' не знайдено в таблиці OperationTypes.")
                : opType.OperationTypeId;
        }

        public void RevaluateAsset(Asset asset, decimal newValue, string? description = null)
        {
            ArgumentNullException.ThrowIfNull(asset);

            if (newValue < 0)
                throw new ArgumentOutOfRangeException(nameof(newValue), "Нова вартість не може бути від'ємною.");

            using var context = _contextFactory();

            var dbAsset = context.Assets.FirstOrDefault(a => a.AssetId == asset.AssetId)
                          ?? throw new InvalidOperationException($"Актив з номером {asset.AssetId} не знайдено.");
            if (dbAsset.IsWrittenOff)
                throw new InvalidOperationException("Неможливо переоцінити списаний актив.");

            int operationTypeId = GetOperationTypeId(context, OperationTypeNames.Revaluation);
            decimal oldValue = dbAsset.PurchaseValue;

            dbAsset.PurchaseValue = newValue;

            context.AssetOperations.Add(new AssetOperation
            {
                AssetId = dbAsset.AssetId,
                OperationTypeId = operationTypeId,
                OperationDate = DateTime.Today,
                Description = description,
                OldValue = oldValue,
                NewValue = newValue
            });

            string note = string.IsNullOrWhiteSpace(description) ? string.Empty : $" Опис: {description}";
            _logService.WriteLog(
                context,
                $"Переоцінка активу '{asset.Name}' (Інв№ {asset.InventoryNumber}): нова вартість {newValue:0.00}.{note}");

            context.SaveChanges();
            asset.PurchaseValue = newValue;
        }

        public void TransferAsset(Asset asset, Location newLocation, string? description = null)
        {
            ArgumentNullException.ThrowIfNull(asset);
            ArgumentNullException.ThrowIfNull(newLocation);

            using var context = _contextFactory();

            var dbAsset = context.Assets.FirstOrDefault(a => a.AssetId == asset.AssetId)
                          ?? throw new InvalidOperationException($"Актив з номером {asset.AssetId} не знайдено.");
            if (dbAsset.IsWrittenOff)
                throw new InvalidOperationException("Неможливо перемістити списаний актив.");

            int operationTypeId = GetOperationTypeId(context, OperationTypeNames.Transfer);
            int oldLocationId = dbAsset.LocationId;

            dbAsset.LocationId = newLocation.LocationId;

            context.AssetOperations.Add(new AssetOperation
            {
                AssetId = dbAsset.AssetId,
                OperationTypeId = operationTypeId,
                OperationDate = DateTime.Today,
                Description = description,
                FromLocationId = oldLocationId,
                ToLocationId = newLocation.LocationId
            });

            string note = string.IsNullOrWhiteSpace(description) ? string.Empty : $" Опис: {description}";
            _logService.WriteLog(
                context,
                $"Переміщення активу '{asset.Name}' (Інв№ {asset.InventoryNumber}) до '{newLocation.Name}'.{note}");

            context.SaveChanges();

            asset.LocationId = newLocation.LocationId;
            asset.Location = newLocation;
        }

        public void WriteOffAsset(Asset asset, string? description = null)
        {
            ArgumentNullException.ThrowIfNull(asset);

            using var context = _contextFactory();

            var dbAsset = context.Assets.FirstOrDefault(a => a.AssetId == asset.AssetId)
                          ?? throw new InvalidOperationException($"Актив з номером {asset.AssetId} не знайдено.");
            if (dbAsset.IsWrittenOff)
                throw new InvalidOperationException("Актив вже було списано раніше.");

            int operationTypeId = GetOperationTypeId(context, OperationTypeNames.WriteOff);
            decimal writeOffValue = dbAsset.PurchaseValue;
            DateTime writeOffDate = DateTime.Today;

            dbAsset.IsWrittenOff = true;
            dbAsset.WriteOffDate = writeOffDate;

            context.AssetOperations.Add(new AssetOperation
            {
                AssetId = dbAsset.AssetId,
                OperationTypeId = operationTypeId,
                OperationDate = writeOffDate,
                Description = description,
                WriteOffValue = writeOffValue
            });

            string note = string.IsNullOrWhiteSpace(description) ? string.Empty : $" Опис: {description}";
            _logService.WriteLog(
                context,
                $"Списання активу '{asset.Name}' (Інв№ {asset.InventoryNumber}).{note}");

            context.SaveChanges();

            asset.IsWrittenOff = true;
            asset.WriteOffDate = writeOffDate;
        }
    }
}