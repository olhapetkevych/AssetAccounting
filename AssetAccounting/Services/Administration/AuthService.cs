using AssetAccounting.Core;
using AssetAccounting.Data;
using AssetAccounting.Models;
using AssetAccounting.Security;
using Microsoft.EntityFrameworkCore;

namespace AssetAccounting.Services.Administration
{
    public class AuthService
    {
        private readonly Func<AppDbContext> _contextFactory;
        private readonly LogService _logService;

        public AuthService()
            : this(() => new AppDbContextFactory().CreateDbContext([]))
        {
        }

        public AuthService(Func<AppDbContext> contextFactory, LogService? logService = null)
        {
            _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
            _logService = logService ?? new LogService(_contextFactory);
        }

        public User? Login(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
                return null;

            using var context = _contextFactory();

            var user = context.Users
                .AsNoTracking()
                .Include(u => u.Role)
                .FirstOrDefault(u => u.Username == username);

            if (user is null)
                return null;

            // 1. Спочатку перевіряємо пароль
            bool isValid = PasswordHelper.VerifyPassword(password, user.PasswordHash);

            if (!isValid)
            {
                // Опціонально: фіксуємо невдалу спробу
                _logService.WriteLog(context, "Невдала спроба входу у систему (невірний пароль).", user.Username);
                context.SaveChanges();
                return null;
            }

            // 2. У разі успіху — записуємо лог і повертаємо користувача
            string roleLabel = user.Role?.Name ?? RoleNames.User;
            _logService.WriteLog(context, $"Вхід у систему (роль: {roleLabel}).", user.Username);
            context.SaveChanges();

            return user;
        }
    }
}