using System.ComponentModel.DataAnnotations;

namespace SuperShopManagement.Models
{
    // Data for the Users list page
    public class UserListViewModel
    {
        public string? Search { get; set; }
        public int? RoleId { get; set; }
        public PagedResult<User> Result { get; set; } = new();
        public List<UserRole> Roles { get; set; } = new();
    }

    // Data for the Add/Edit user form
    public class UserFormViewModel
    {
        public int Id { get; set; }

        [Required, MaxLength(100), Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required, MaxLength(50)]
        [RegularExpression(@"^[a-zA-Z0-9_.]+$", ErrorMessage = "Use letters, numbers, dot or underscore only.")]
        public string Username { get; set; } = string.Empty;

        [EmailAddress, MaxLength(100)]
        public string? Email { get; set; }

        [Phone, MaxLength(20)]
        public string? Phone { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Please select a role.")]
        [Display(Name = "Role")]
        public int UserRoleId { get; set; }

        [StringLength(100, MinimumLength = 6), DataType(DataType.Password)]
        public string? Password { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        public List<UserRole> Roles { get; set; } = new();
    }
}