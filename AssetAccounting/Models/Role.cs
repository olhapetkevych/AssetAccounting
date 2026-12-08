using System.ComponentModel.DataAnnotations;

namespace AssetAccounting.Models
{
    public class Role
    {
        [Key]
        public int RoleId { get; set; }
        public string Name { get; set; } = null!;
        public ICollection<User> Users { get; set; } = [];
    }
}
