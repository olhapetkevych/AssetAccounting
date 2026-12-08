using Microsoft.EntityFrameworkCore.Design;

namespace AssetAccounting.Data
{
    public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args) =>
            new(DbContextConfiguration.CreateOptions());
    }
}
