using System.ComponentModel.DataAnnotations;

namespace SuperShopManagement.Models
{
    public class MenuFormViewModel
    {
        public int Id { get; set; }

        [Required, MaxLength(60)]
        public string Title { get; set; } = string.Empty;

        [Required, MaxLength(50)]
        [RegularExpression(@"^bi-[a-z0-9-]+$", ErrorMessage = "Icon must look like bi-people (lowercase, starts with bi-).")]
        public string Icon { get; set; } = "bi-circle";

        [Required, MaxLength(50)]
        [RegularExpression(@"^[A-Za-z]+$", ErrorMessage = "Letters only, without the word Controller.")]
        public string Controller { get; set; } = string.Empty;

        [Required, MaxLength(50)]
        [RegularExpression(@"^[A-Za-z]+$", ErrorMessage = "Letters only.")]
        public string Action { get; set; } = "Index";

        [Display(Name = "Permission needed")]
        public string? PermissionCode { get; set; }

        [Range(0, 999), Display(Name = "Sort order")]
        public int SortOrder { get; set; } = 10;

        [Display(Name = "Visible")]
        public bool IsActive { get; set; } = true;

        [Required, MaxLength(40), Display(Name = "Sidebar group")]
        public string GroupName { get; set; } = "General";

        [MaxLength(200), Display(Name = "Hover description")]
        public string? Description { get; set; }

        // used only to fill the dropdown and suggestions
        public List<Permission> Permissions { get; set; } = new();
        public List<string> ControllerNames { get; set; } = new();
    }
}