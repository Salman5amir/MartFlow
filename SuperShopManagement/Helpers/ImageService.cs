using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace SuperShopManagement.Helpers
{
    // Saves images in Cloudinary when it is configured (hosting),
    // otherwise in wwwroot/uploads (local development).
    public class ImageService
    {
        private readonly HttpClient _http;
        private readonly IConfiguration _config;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<ImageService> _log;

        public ImageService(HttpClient http, IConfiguration config, IWebHostEnvironment env, ILogger<ImageService> log)
        {
            _http = http;
            _config = config;
            _env = env;
            _log = log;
        }

        private string? CloudName => _config["Cloudinary:CloudName"];
        private string? ApiKey => _config["Cloudinary:ApiKey"];
        private string? ApiSecret => _config["Cloudinary:ApiSecret"];

        private bool UseCloud => !string.IsNullOrWhiteSpace(CloudName)
                               && !string.IsNullOrWhiteSpace(ApiKey)
                               && !string.IsNullOrWhiteSpace(ApiSecret);

        // Cloudinary signature: SHA-1 of the sorted parameters followed by the API secret
        private string Sign(string toSign) =>
            Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(toSign + ApiSecret))).ToLowerInvariant();

        public async Task<(string? Url, string? Error)> SaveAsync(IFormFile file, string folder)
        {
            if (!UseCloud)
                return await ImageHelper.SaveImageAsync(file, _env.WebRootPath, folder);

            var error = await ImageHelper.ValidateAsync(file, folder);
            if (error != null) return (null, error);

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var publicId = $"martflow/{folder}/{Guid.NewGuid():N}";
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
            var signature = Sign($"public_id={publicId}&timestamp={timestamp}");

            try
            {
                using var form = new MultipartFormDataContent();
                await using var stream = file.OpenReadStream();
                form.Add(new StreamContent(stream), "file", "image" + ext);
                form.Add(new StringContent(ApiKey!), "api_key");
                form.Add(new StringContent(timestamp), "timestamp");
                form.Add(new StringContent(publicId), "public_id");
                form.Add(new StringContent(signature), "signature");

                using var res = await _http.PostAsync($"https://api.cloudinary.com/v1_1/{CloudName}/image/upload", form);
                var json = await res.Content.ReadAsStringAsync();

                if (!res.IsSuccessStatusCode)
                {
                    _log.LogWarning("Cloudinary upload failed {Status}: {Body}", (int)res.StatusCode,
                        json.Length > 400 ? json[..400] : json);
                    return (null, "The image could not be uploaded. Please try again.");
                }

                var url = JsonNode.Parse(json)?["secure_url"]?.GetValue<string>();
                return string.IsNullOrEmpty(url)
                    ? (null, "The image could not be uploaded. Please try again.")
                    : (url, null);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                _log.LogWarning(ex, "Cloudinary upload failed");
                return (null, "The image could not be uploaded. Please try again.");
            }
        }

        public async Task DeleteAsync(string? url, string folder)
        {
            if (string.IsNullOrEmpty(url)) return;

            // Old files saved on this machine
            if (url.StartsWith("/uploads/"))
            {
                ImageHelper.DeleteImage(url, _env.WebRootPath, folder);
                return;
            }

            if (!UseCloud) return;

            // Only delete images that this app uploaded (martflow/<folder>/<32 hex characters>)
            var m = Regex.Match(url,
                @"^https://res\.cloudinary\.com/" + Regex.Escape(CloudName!) +
                @"/image/upload/(?:v\d+/)?(martflow/" + Regex.Escape(folder) + @"/[0-9a-f]{32})\.(?:jpg|jpeg|png|webp)$",
                RegexOptions.IgnoreCase);
            if (!m.Success) return;

            var publicId = m.Groups[1].Value;
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();

            try
            {
                using var form = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["public_id"] = publicId,
                    ["timestamp"] = timestamp,
                    ["api_key"] = ApiKey!,
                    ["signature"] = Sign($"public_id={publicId}&timestamp={timestamp}")
                });
                using var res = await _http.PostAsync($"https://api.cloudinary.com/v1_1/{CloudName}/image/destroy", form);
                if (!res.IsSuccessStatusCode)
                    _log.LogWarning("Cloudinary delete failed {Status}", (int)res.StatusCode);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _log.LogWarning(ex, "Cloudinary delete failed");   // not fatal: the product is still saved
            }
        }
    }
}