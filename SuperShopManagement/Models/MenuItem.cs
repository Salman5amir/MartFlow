using System.ComponentModel.DataAnnotations;

namespace SuperShopManagement.Models
{
    public class MenuItem
    {
        public int Id { get; set; }

        [Required, MaxLength(60)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(50)]
        public string Icon { get; set; } = "bi-circle";        // Bootstrap Icons class

        [Required, MaxLength(50)]
        public string Controller { get; set; } = string.Empty;

        [Required, MaxLength(50)]
        public string Action { get; set; } = "Index";

        [MaxLength(100)]
        public string? PermissionCode { get; set; }            // null = any logged-in user

        public int SortOrder { get; set; }

        public bool IsActive { get; set; } = true;

        [Required, MaxLength(40)]
        public string GroupName { get; set; } = "General";

        [MaxLength(200)]
        public string? Description { get; set; }
    }
}