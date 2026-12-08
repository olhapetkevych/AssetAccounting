using System.ComponentModel.DataAnnotations;

namespace AssetAccounting.Models
{
    public class Asset
    {
        [Key]
        public int AssetId { get; set; }
        public string Name { get; set; } = null!;
        public string InventoryNumber { get; set; } = null!;
        public decimal PurchaseValue { get; set; }
        public DateTime PurchaseDate { get; set; }
        public int UsefulLifeYears { get; set; }
        public int CategoryId { get; set; }
        public int LocationId { get; set; }
        public bool IsWrittenOff { get; set; }
        public DateTime? WriteOffDate { get; set; }
        public AssetCategory Category { get; set; } = null!;
        public Location Location { get; set; } = null!;
        public ICollection<DepreciationRecord> DepreciationRecords { get; set; } = [];
        public ICollection<AssetOperation> Operations { get; set; } = [];
    }
}
