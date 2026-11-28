using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SuperShopManagement.Data;

namespace SuperShopManagement.Helpers
{
    public class CompanyInfo
    {
        public string Name { get; set; } = "MartFlow";
        public string? Address { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? LogoUrl { get; set; }
    }

    public class CompanyInfoService
    {
        private const string CacheKey = "company-info";
        private readonly AppDbContext _db;
        private readonly IMemoryCache _cache;

        public CompanyInfoService(AppDbContext db, IMemoryCache cache)
        {
            _db = db;
            _cache = cache;
        }

        public async Task<CompanyInfo> GetAsync()
        {
            var info = await _cache.GetOrCreateAsync(CacheKey, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);

                var c = await _db.Companies.AsNoTracking().OrderBy(x => x.Id).FirstOrDefaultAsync();
                return c == null
                    ? new CompanyInfo()
                    : new CompanyInfo
                    {
                        Name = c.Name,
                        Address = c.Address,
                        Phone = c.Phone,
                        Email = c.Email,
                        LogoUrl = c.LogoUrl
                    };
            });

            return info ?? new CompanyInfo();
        }

        public void Clear() => _cache.Remove(CacheKey);
    }
}