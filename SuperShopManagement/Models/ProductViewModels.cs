using System.ComponentModel.DataAnnotations;

namespace SuperShopManagement.Models
{
    public class ProductListViewModel
    {
        public string? Search { get; set; }
        public int? CategoryId { get; set; }
        public bool LowStock { get; set; }
        public PagedResult<Product> Result { get; set; } = new();
        public List<Category> Categories { get; set; } = new();
    }

    public class ProductFormViewModel
    {
        public int Id { get; set; }

        [Required, MaxLength(150), Display(Name = "Product name")]
        public string Name { get; set; } = string.Empty;

        [MaxLength(50)]
        public string? Barcode { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Please select a category.")]
        [Display(Name = "Category")]
        public int CategoryId { get; set; }

        [Required, MaxLength(20)]
        public string Unit { get; set; } = "pcs";

        [Range(0, 9999999), Display(Name = "Cost price")]
        public decimal CostPrice { get; set; }

        [Range(0.01, 9999999, ErrorMessage = "Sell price must be greater than zero."), Display(Name = "Sell price")]
        public decimal SellPrice { get; set; }

        [Range(0, 9999999), Display(Name = "Opening stock")]
        public int StockQuantity { get; set; }

        [Range(0, 9999999), Display(Name = "Reorder level")]
        public int ReorderLevel { get; set; } = 10;

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        // ----- image -----
        public string? ImageUrl { get; set; }

        [Display(Name = "Product image")]
        public IFormFile? ImageFile { get; set; }

        [Display(Name = "Remove current image")]
        public bool RemoveImage { get; set; }

        public List<Category> Categories { get; set; } = new();
    }

    public class CategoryFormViewModel
    {
        public int Id { get; set; }

        [Required, MaxLength(80), Display(Name = "Category name")]
        public string Name { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? Description { get; set; }

        [Required, MaxLength(50), RegularExpression(@"^bi-[a-z0-9-]+$", ErrorMessage = "Pick an icon from the grid.")]
        public string Icon { get; set; } = "bi-tag";

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }
}