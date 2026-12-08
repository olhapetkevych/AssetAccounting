using System.ComponentModel.DataAnnotations;

namespace AssetAccounting.Models
{
    public class AssetCategory
    {
        [Key]
        public int CategoryId { get; set; }
        public string Name { get; set; } = null!;
        public ICollection<Asset> Assets { get; set; } = [];
    }
}
