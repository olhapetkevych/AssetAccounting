using AssetAccounting.Core;
using AssetAccounting.Data;
using AssetAccounting.Models;
using AssetAccounting.Security;
using Microsoft.EntityFrameworkCore;

namespace AssetAccounting.Services.Administration
{
    public class LogService
    {
        private readonly Func<AppDbContext> _contextFactory;

        public LogService()
            : this(() => new AppDbContextFactory().CreateDbContext([]))
        {
        }

        public LogService(Func<AppDbContext> contextFactory)
        {
            _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
        }

        public List<LogEntry> GetLogs()
        {
            using var context = _contextFactory();

            return [.. context.LogEntries
                .AsNoTracking()
                .OrderByDescending(l => l.Timestamp)
                .ThenByDescending(l => l.LogEntryId)];
        }

        public void WriteLog(string action, string? username = null)
        {
            if (string.IsNullOrWhiteSpace(action))
                return;

            using var context = _contextFactory();

            var entry = new LogEntry
            {
                Timestamp = DateTime.Now,
                Username = !string.IsNullOrWhiteSpace(username)
                    ? username
                    : CurrentUser.User?.Username ?? RoleNames.Viewer,
                Action = action
            };

            context.LogEntries.Add(entry);
            context.SaveChanges();
        }

        public void WriteLog(AppDbContext context, string action, string? username = null)
        {
            if (string.IsNullOrWhiteSpace(action))
                return;

            var entry = new LogEntry
            {
                Timestamp = DateTime.Now,
                Username = !string.IsNullOrWhiteSpace(username)
                    ? username
                    : CurrentUser.User?.Username ?? RoleNames.Viewer,
                Action = action
            };

            // Додаємо запис у ТОЙ САМИЙ контекст БЕЗ окремого SaveChanges()
            context.LogEntries.Add(entry);
        }

        public void ClearLogs()
        {
            using var context = _contextFactory();
            context.LogEntries.ExecuteDelete();
        }
    }
}