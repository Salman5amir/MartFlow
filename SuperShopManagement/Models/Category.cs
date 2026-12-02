using System.ComponentModel.DataAnnotations;

namespace SuperShopManagement.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required, MaxLength(80)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        [MaxLength(50)]
        public string Icon { get; set; } = "bi-tag";

        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}