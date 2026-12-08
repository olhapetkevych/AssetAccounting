using AssetAccounting.Models;
using AssetAccounting.Security;

namespace AssetAccounting.Data
{
    public static class DatabaseInitializer
    {
        public static void Initialize(AppDbContext db)
        {
            // Створює БД та таблиці за моделлю, якщо ще не існують
            db.Database.EnsureCreated();

            SeedRoles(db);
            SeedOperationTypes(db);
            SeedDepreciationMethods(db);
            SeedCategories(db);
            SeedLocations(db);
            SeedUsers(db);
            SeedAssetsAndRelatedData(db);
            SeedLogs(db);
        }

        private static void SeedRoles(AppDbContext db)
        {
            if (db.Roles.Any()) return;

            db.Roles.AddRange(
                new Role { Name = "Адміністратор" },
                new Role { Name = "Користувач" }
            );
            db.SaveChanges();
        }

        private static void SeedOperationTypes(AppDbContext db)
        {
            if (db.OperationTypes.Any()) return;

            db.OperationTypes.AddRange(
                new OperationType { Name = "Переміщення" },
                new OperationType { Name = "Переоцінка" },
                new OperationType { Name = "Списання" }
            );
            db.SaveChanges();
        }

        private static void SeedDepreciationMethods(AppDbContext db)
        {
            if (db.DepreciationMethods.Any()) return;

#pragma warning disable S1192 // "ЩЕ НЕ ГОТОВО!" - бо реально ще не готово нічого з іншими методами, опис -в останню чергу
            db.DepreciationMethods.AddRange(
                new DepreciationMethod
                {
                    Name = "Прямолінійний",
                    Description = "Прямолінійний метод амортизації: A = (Первісна вартість – Ліквідаційна вартість) / Строк корисного використання",
                    IsActive = true
                },
                new DepreciationMethod { Name = "Зменшення залишкової вартості", Description = "ЩЕ НЕ ГОТОВО!", IsActive = false },
                new DepreciationMethod { Name = "Прискореного зменшення залишкової вартості", Description = "ЩЕ НЕ ГОТОВО!", IsActive = false },
                new DepreciationMethod { Name = "Кумулятивний", Description = "ЩЕ НЕ ГОТОВО!", IsActive = false },
                new DepreciationMethod { Name = "Виробничий", Description = "ЩЕ НЕ ГОТОВО!", IsActive = false }
            );
#pragma warning restore S1192
            db.SaveChanges();
        }

        private static void SeedCategories(AppDbContext db)
        {
            if (db.AssetCategories.Any()) return;

            db.AssetCategories.AddRange(
                new AssetCategory { Name = "Машини" },
                new AssetCategory { Name = "Обладнання" },
                new AssetCategory { Name = "Меблі" }
            );
            db.SaveChanges();
        }

        private static void SeedLocations(AppDbContext db)
        {
            if (db.Locations.Any()) return;

            db.Locations.AddRange(
                new Location { Name = "Цех №1" },
                new Location { Name = "Склад" },
                new Location { Name = "Адміністрація" }
            );
            db.SaveChanges();
        }

        private static void SeedUsers(AppDbContext db)
        {
            if (db.Users.Any()) return;

            var adminRole = db.Roles.First(r => r.Name == "Адміністратор");
            var userRole = db.Roles.First(r => r.Name == "Користувач");

            db.Users.AddRange(
                new User
                {
                    Username = "admin",
                    PasswordHash = PasswordHelper.HashPassword("Admin123!"),
                    RoleId = adminRole.RoleId
                },
                new User
                {
                    Username = "user1",
                    PasswordHash = PasswordHelper.HashPassword("User123!"),
                    RoleId = userRole.RoleId
                }
            );
            db.SaveChanges();
        }

        private static void SeedAssetsAndRelatedData(AppDbContext db)
        {
            if (!db.Assets.Any())
            {
                var machines = db.AssetCategories.First(c => c.Name == "Машини");
                var equipment = db.AssetCategories.First(c => c.Name == "Обладнання");
                var furniture = db.AssetCategories.First(c => c.Name == "Меблі");

                var workshop1 = db.Locations.First(l => l.Name == "Цех №1");
                var warehouse = db.Locations.First(l => l.Name == "Склад");
                var adminOffice = db.Locations.First(l => l.Name == "Адміністрація");

#pragma warning disable S6562 //пофіксити найкращим чином - замінити на DateOnly, але поки використовую в проекті DateTime
                db.Assets.AddRange(
                    new Asset
                    {
                        Name = "Верстат токарний",
                        InventoryNumber = "INV-001",
                        PurchaseValue = 120000.00m,
                        PurchaseDate = new DateTime(2020, 1, 15),
                        UsefulLifeYears = 10,
                        CategoryId = machines.CategoryId,
                        LocationId = workshop1.LocationId,
                        IsWrittenOff = false,
                        WriteOffDate = null
                    },
                    new Asset
                    {
                        Name = "Свердлильний станок",
                        InventoryNumber = "INV-002",
                        PurchaseValue = 85000.00m,
                        PurchaseDate = new DateTime(2021, 6, 1),
                        UsefulLifeYears = 8,
                        CategoryId = equipment.CategoryId,
                        LocationId = warehouse.LocationId,
                        IsWrittenOff = false,
                        WriteOffDate = null
                    },
                    new Asset
                    {
                        Name = "Стіл офісний",
                        InventoryNumber = "INV-003",
                        PurchaseValue = 4500.00m,
                        PurchaseDate = new DateTime(2023, 3, 10),
                        UsefulLifeYears = 5,
                        CategoryId = furniture.CategoryId,
                        LocationId = adminOffice.LocationId,
                        IsWrittenOff = false,
                        WriteOffDate = null
                    }
                );
                db.SaveChanges();
            }

            if (!db.DepreciationRecords.Any())
            {
                var inv1 = db.Assets.First(a => a.InventoryNumber == "INV-001");
                var inv2 = db.Assets.First(a => a.InventoryNumber == "INV-002");
                var inv3 = db.Assets.First(a => a.InventoryNumber == "INV-003");

                db.DepreciationRecords.AddRange(
                    new DepreciationRecord { AssetId = inv1.AssetId, Period = new DateTime(2021, 12, 31), DepreciationAmount = 12000.00m, RemainingValue = 108000.00m },
                    new DepreciationRecord { AssetId = inv1.AssetId, Period = new DateTime(2022, 12, 31), DepreciationAmount = 12000.00m, RemainingValue = 96000.00m },
                    new DepreciationRecord { AssetId = inv2.AssetId, Period = new DateTime(2022, 12, 31), DepreciationAmount = 10625.00m, RemainingValue = 74375.00m },
                    new DepreciationRecord { AssetId = inv3.AssetId, Period = new DateTime(2023, 12, 31), DepreciationAmount = 900.00m, RemainingValue = 3600.00m }
                );
                db.SaveChanges();
            }

            if (!db.AssetOperations.Any())
            {
                var inv1 = db.Assets.First(a => a.InventoryNumber == "INV-001");
                var inv3 = db.Assets.First(a => a.InventoryNumber == "INV-003");

                var moveOp = db.OperationTypes.First(o => o.Name == "Переміщення");
                var revalueOp = db.OperationTypes.First(o => o.Name == "Переоцінка");

                var workshop1 = db.Locations.First(l => l.Name == "Цех №1");
                var warehouse = db.Locations.First(l => l.Name == "Склад");

                db.AssetOperations.AddRange(
                    new AssetOperation
                    {
                        AssetId = inv1.AssetId,
                        OperationTypeId = moveOp.OperationTypeId,
                        OperationDate = new DateTime(2022, 3, 1),
                        Description = "Переміщено з цеху до складу",
                        FromLocationId = workshop1.LocationId,
                        ToLocationId = warehouse.LocationId,
                        OldValue = null,
                        NewValue = null,
                        WriteOffValue = null
                    },
                    new AssetOperation
                    {
                        AssetId = inv3.AssetId,
                        OperationTypeId = revalueOp.OperationTypeId,
                        OperationDate = new DateTime(2024, 1, 15),
                        Description = "Переоцінка вартості згідно акту",
                        FromLocationId = null,
                        ToLocationId = null,
                        OldValue = 4500.00m,
                        NewValue = 4500.00m,
                        WriteOffValue = null
                    }
                );
                db.SaveChanges();
            }
        }
#pragma warning restore S6562

        private static void SeedLogs(AppDbContext db)
        {
            if (db.LogEntries.Any()) return;

            db.LogEntries.AddRange(
                new LogEntry { Timestamp = DateTime.Now, Username = "admin", Action = "Додано актив INV-001" },
                new LogEntry { Timestamp = DateTime.Now, Username = "user1", Action = "Переглянуто журнал змін" }
            );
            db.SaveChanges();
        }
    }
}