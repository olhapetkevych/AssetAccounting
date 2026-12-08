using Microsoft.EntityFrameworkCore;

namespace AssetAccounting.Data
{
    public static class DbContextConfiguration
    {
        public const string DefaultConnectionString =
            "Server=.;Database=AssetAccounting;Trusted_Connection=True;TrustServerCertificate=true;";

        public static DbContextOptions<AppDbContext> CreateOptions(string? connectionString = null)
        {
            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            optionsBuilder.UseSqlServer(connectionString ?? DefaultConnectionString);
            return optionsBuilder.Options;
        }

        public static AppDbContext CreateContext() => new(CreateOptions());
    }
}