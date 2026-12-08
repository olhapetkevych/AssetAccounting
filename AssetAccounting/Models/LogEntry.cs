using System.ComponentModel.DataAnnotations;

namespace AssetAccounting.Models
{
    public class LogEntry
    {
        [Key]
        public int LogEntryId { get; set; }
        public DateTime Timestamp { get; set; }
        public string Username { get; set; } = null!;
        public string Action { get; set; } = null!;
    }
}
