using System.ComponentModel.DataAnnotations;

namespace AssetAccounting.Models
{
    public class DepreciationRecord
    {
        [Key]
        public int DepreciationRecordId { get; set; }
        public int AssetId { get; set; }
        public DateTime Period { get; set; }
        public decimal DepreciationAmount { get; set; }
        public decimal RemainingValue { get; set; }
        public Asset Asset { get; set; } = null!;
    }
}
