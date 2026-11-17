using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperShopManagement.Data;

namespace SuperShopManagement.ViewComponents
{
    public class SidebarMenuViewComponent : ViewComponent
    {
        private readonly AppDbContext _db;
        public SidebarMenuViewComponent(AppDbContext db) => _db = db;

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = UserClaimsPrincipal;
            var perms = user.FindAll("Permission").Select(c => c.Value).ToHashSet();
            var isAdmin = user.IsInRole("Admin");

            var items = await _db.MenuItems
                .Where(m => m.IsActive)
                .OrderBy(m => m.SortOrder)
                .ToListAsync();

            var visible = items
                .Where(m => m.PermissionCode == null || isAdmin || perms.Contains(m.PermissionCode))
                .ToList();

            return View(visible);
        }
    }
}