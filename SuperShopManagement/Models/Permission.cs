using System.ComponentModel.DataAnnotations;

namespace SuperShopManagement.Models
{
    public class Permission
    {
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string Code { get; set; } = string.Empty;      // e.g. Products.View

        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;      // e.g. View products

        [MaxLength(50)]
        public string GroupName { get; set; } = "General";    // for grouping on screen

        public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
    }
}