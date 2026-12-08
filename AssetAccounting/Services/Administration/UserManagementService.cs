using AssetAccounting.Core;
using AssetAccounting.Data;
using AssetAccounting.Models;
using AssetAccounting.Security;
using Microsoft.EntityFrameworkCore;

namespace AssetAccounting.Services.Administration
{
    public class UserManagementService
    {
        private readonly Func<AppDbContext> _contextFactory;
        private readonly LogService _logService;

        public UserManagementService()
            : this(() => new AppDbContextFactory().CreateDbContext([]))
        {
        }

        public UserManagementService(Func<AppDbContext> contextFactory, LogService? logService = null)
        {
            _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
            _logService = logService ?? new LogService(_contextFactory);
        }

        public List<User> GetUsers()
        {
            using var context = _contextFactory();

            return [.. context.Users
                .AsNoTracking()
                .Include(u => u.Role)
                .OrderBy(u => u.Username)];
        }

        public List<Role> GetRoles()
        {
            using var context = _contextFactory();

            return [.. context.Roles
                .AsNoTracking()
                .OrderBy(r => r.Name)];
        }

        public User CreateUser(string username, string password, int roleId)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("Вкажіть логін користувача.", nameof(username));

            if (string.IsNullOrWhiteSpace(password))
                throw new ArgumentException("Вкажіть пароль користувача.", nameof(password));

            using var context = _contextFactory();

            string cleanUsername = username.Trim();

            bool exists = context.Users.Any(u => u.Username == cleanUsername);
            if (exists)
                throw new InvalidOperationException($"Користувач '{cleanUsername}' уже існує.");

            var role = context.Roles.FirstOrDefault(r => r.RoleId == roleId)
                ?? throw new InvalidOperationException("Обрану роль не знайдено.");

            var user = new User
            {
                Username = cleanUsername,
                PasswordHash = PasswordHelper.HashPassword(password),
                RoleId = role.RoleId
            };

            context.Users.Add(user);

            _logService.WriteLog(context, $"Додано: {role.Name} {cleanUsername}");

            context.SaveChanges();

            user.Role = role;
            return user;
        }

        public User UpdateUser(int userId, string username, int roleId, string? newPassword = null)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("Вкажіть логін користувача.", nameof(username));

            using var context = _contextFactory();

            var dbUser = context.Users
                .Include(u => u.Role)
                .FirstOrDefault(u => u.UserId == userId)
                ?? throw new InvalidOperationException("Користувача не знайдено.");

            var newRole = context.Roles.FirstOrDefault(r => r.RoleId == roleId)
                ?? throw new InvalidOperationException("Обрану роль не знайдено.");

            string cleanUsername = username.Trim();

            bool duplicateUsername = context.Users
                .Any(u => u.UserId != userId && u.Username == cleanUsername);
            if (duplicateUsername)
                throw new InvalidOperationException($"Логін '{cleanUsername}' вже використовується іншим користувачем.");

            EnsureAtLeastOneAdminRemains(context, userId, newRole.Name);

            dbUser.Username = cleanUsername;
            dbUser.RoleId = newRole.RoleId;

            if (!string.IsNullOrWhiteSpace(newPassword))
            {
                dbUser.PasswordHash = PasswordHelper.HashPassword(newPassword);
            }

            _logService.WriteLog(context, $"Оновлено: {newRole.Name} {cleanUsername}");

            context.SaveChanges();

            dbUser.Role = newRole;
            return dbUser;
        }

        public void DeleteUser(int userId)
        {
            using var context = _contextFactory();

            var dbUser = context.Users
                .Include(u => u.Role)
                .FirstOrDefault(u => u.UserId == userId)
                ?? throw new InvalidOperationException("Користувача не знайдено.");

            EnsureAtLeastOneAdminRemains(context, userId, nextRoleName: null);

            context.Users.Remove(dbUser);

            _logService.WriteLog(context, $"Видалено: {dbUser.Role.Name} {dbUser.Username}");

            context.SaveChanges();
        }

        private static void EnsureAtLeastOneAdminRemains(AppDbContext context, int targetUserId, string? nextRoleName)
        {
            var targetUser = context.Users
                .Include(u => u.Role)
                .FirstOrDefault(u => u.UserId == targetUserId);

            if (targetUser is null)
                return;

            bool isCurrentlyAdmin = string.Equals(
                targetUser.Role?.Name,
                RoleNames.Admin,
                StringComparison.OrdinalIgnoreCase);

            bool staysAdmin = !string.IsNullOrWhiteSpace(nextRoleName)
                && string.Equals(nextRoleName, RoleNames.Admin, StringComparison.OrdinalIgnoreCase);

            if (!isCurrentlyAdmin || staysAdmin)
                return;

            bool hasAnotherAdmin = context.Users
                .Include(u => u.Role)
                .Any(u => u.UserId != targetUserId
                       && u.Role != null
                       && u.Role.Name == RoleNames.Admin);

            if (!hasAnotherAdmin)
                throw new InvalidOperationException(
                    "Неможливо змінити роль або видалити користувача: у системі повинен залишатися хоча б один адміністратор.");
        }
    }
}