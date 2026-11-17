using Microsoft.AspNetCore.Mvc;
using SuperShopManagement.Security;

namespace SuperShopManagement.Controllers
{
    [HasPermission("Admin.Access")]
    public class AdminController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}