using System.ComponentModel.DataAnnotations;

namespace AssetAccounting.Models
{
    public class DepreciationMethod
    {
        [Key]
        public int DepreciationMethodId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}