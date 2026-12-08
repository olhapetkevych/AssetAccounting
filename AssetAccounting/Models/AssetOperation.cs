using System.ComponentModel.DataAnnotations;

namespace AssetAccounting.Models
{
    public class AssetOperation
    {
        [Key]
        public int OperationId { get; set; }
        public int AssetId { get; set; }
        public int OperationTypeId { get; set; }
        public DateTime OperationDate { get; set; }
        public string? Description { get; set; }
        public int? FromLocationId { get; set; }
        public int? ToLocationId { get; set; }
        public decimal? OldValue { get; set; }
        public decimal? NewValue { get; set; }
        public decimal? WriteOffValue { get; set; }
        public Asset Asset { get; set; } = null!;
        public OperationType OperationType { get; set; } = null!;
        public Location? FromLocation { get; set; }
        public Location? ToLocation { get; set; }
    }
}
