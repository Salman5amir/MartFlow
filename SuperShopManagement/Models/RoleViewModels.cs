using System.ComponentModel.DataAnnotations;

namespace SuperShopManagement.Models
{
    public class RoleListItem
    {
        public int Id { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        public int UserCount { get; set; }
        public int PermissionCount { get; set; }
    }

    public class RoleFormViewModel
    {
        public int Id { get; set; }

        [Required, MaxLength(50), Display(Name = "Role name")]
        public string RoleName { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? Description { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }

    public class PermissionCheck
    {
        public int PermissionId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string GroupName { get; set; } = string.Empty;
        public bool Selected { get; set; }
    }

    public class RolePermissionsViewModel
    {
        public int RoleId { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public List<PermissionCheck> Items { get; set; } = new();
    }
}