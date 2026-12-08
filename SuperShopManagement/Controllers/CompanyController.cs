using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperShopManagement.Data;
using SuperShopManagement.Helpers;
using SuperShopManagement.Models;
using SuperShopManagement.Security;

namespace SuperShopManagement.Controllers
{
    [HasPermission("Company.Manage")]
    public class CompanyController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly CompanyInfoService _info;

        private readonly ImageService _images;

        public CompanyController(AppDbContext db, IWebHostEnvironment env, CompanyInfoService info, ImageService images)
        {
            _db = db;
            _env = env;
            _info = info;
            _images = images;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var c = await _db.Companies.OrderBy(x => x.Id).FirstOrDefaultAsync();
            if (c == null) return NotFound();

            return View(new CompanySettingsViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Address = c.Address,
                Phone = c.Phone,
                Email = c.Email,
                LogoUrl = c.LogoUrl
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(CompanySettingsViewModel model)
        {
            var c = await _db.Companies.FindAsync(model.Id);
            if (c == null) return NotFound();

            if (!ModelState.IsValid)
            {
                model.LogoUrl = c.LogoUrl;
                return View(model);
            }

            if (model.LogoFile is { Length: > 0 })
            {
                var (url, error) = await _images.SaveAsync(model.LogoFile, "company");
                if (error != null)
                {
                    ModelState.AddModelError(nameof(model.LogoFile), error);
                    model.LogoUrl = c.LogoUrl;
                    return View(model);
                }

                await _images.DeleteAsync(c.LogoUrl, "company");   // remove the old file
                c.LogoUrl = url;
            }
            else if (model.RemoveLogo)
            {
                await _images.DeleteAsync(c.LogoUrl, "company");
                c.LogoUrl = null;
            }

            c.Name = model.Name.Trim();
            c.Address = string.IsNullOrWhiteSpace(model.Address) ? null : model.Address.Trim();
            c.Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();
            c.Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim();
            await _db.SaveChangesAsync();

            _info.Clear();   // the sidebar, login page and title show the new values at once

            TempData["Success"] = "Company settings were saved.";
            return RedirectToAction(nameof(Index));
        }
    }
}