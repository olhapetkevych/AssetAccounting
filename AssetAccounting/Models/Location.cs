using System.ComponentModel.DataAnnotations;

namespace AssetAccounting.Models
{
    public class Location
    {
        [Key]
        public int LocationId { get; set; }
        public string Name { get; set; } = null!;
        public ICollection<Asset> Assets { get; set; } = [];
    }
}
