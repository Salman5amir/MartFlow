using System.ComponentModel.DataAnnotations;

namespace SuperShopManagement.Models
{
    public class UserRole
    {
        public int Id { get; set; }

        [Required, MaxLength(50)]
        public string RoleName { get; set; } = string.Empty;   // Admin, Manager, Cashier

        [MaxLength(200)]
        public string? Description { get; set; }

        public ICollection<User> Users { get; set; } = new List<User>();
    }
}