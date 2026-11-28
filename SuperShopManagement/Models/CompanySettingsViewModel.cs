using System.ComponentModel.DataAnnotations;

namespace SuperShopManagement.Models
{
    public class CompanySettingsViewModel
    {
        public int Id { get; set; }

        [Required, MaxLength(150), Display(Name = "Company name")]
        public string Name { get; set; } = string.Empty;

        [MaxLength(250)]
        public string? Address { get; set; }

        [Phone, MaxLength(20)]
        public string? Phone { get; set; }

        [EmailAddress, MaxLength(100)]
        public string? Email { get; set; }

        public string? LogoUrl { get; set; }

        [Display(Name = "Logo")]
        public IFormFile? LogoFile { get; set; }

        [Display(Name = "Remove current logo")]
        public bool RemoveLogo { get; set; }
    }
}