using System.ComponentModel.DataAnnotations;

namespace SuperShopManagement.Models
{
    public class Supplier
    {
        public int Id { get; set; }

        [Required, MaxLength(120)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? ContactPerson { get; set; }

        [MaxLength(20)]
        public string? Phone { get; set; }

        [MaxLength(100)]
        public string? Email { get; set; }

        [MaxLength(250)]
        public string? Address { get; set; }

        public bool IsActive { get; set; } = true;

        public ICollection<Purchase> Purchases { get; set; } = new List<Purchase>();
    }
}