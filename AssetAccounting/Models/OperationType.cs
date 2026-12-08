using System.ComponentModel.DataAnnotations;

namespace AssetAccounting.Models
{
    public class OperationType
    {
        [Key]
        public int OperationTypeId { get; set; }
        public string Name { get; set; } = null!;
        public ICollection<AssetOperation> Operations { get; set; } = [];
    }
}
