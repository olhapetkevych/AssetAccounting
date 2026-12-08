using AssetAccounting.Data;
using AssetAccounting.DTO;
using Microsoft.EntityFrameworkCore;

namespace AssetAccounting.Services.Reporting
{
    public class ReportService
    {
        private readonly Func<AppDbContext> _contextFactory;

        public ReportService()
            : this(() => new AppDbContextFactory().CreateDbContext([]))
        {
        }

        public ReportService(Func<AppDbContext> contextFactory)
        {
            _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
        }

        public List<AssetReportItem> GetAssetsReport(bool includeWrittenOff = true)
        {
            using var context = _contextFactory();

            var query = context.Assets.AsNoTracking();

            if (!includeWrittenOff)
            {
                query = query.Where(a => !a.IsWrittenOff);
            }

            return [.. query
                .OrderBy(a => a.Name) 
                // або .OrderBy(a => a.InventoryNumber) для гарантування стабільного порядку елементів у звітах
                .Select(a => new AssetReportItem
                {
                    InventoryNumber = a.InventoryNumber,
                    Name = a.Name,
                    InitialCost = a.PurchaseValue,
                    ResidualValue = a.DepreciationRecords
                        .OrderByDescending(r => r.Period)
                        .ThenByDescending(r => r.DepreciationRecordId)
                        .Select(r => (decimal?)r.RemainingValue)
                        .FirstOrDefault() ?? a.PurchaseValue,
                    Location = a.Location.Name
                })];
        }
    }
}