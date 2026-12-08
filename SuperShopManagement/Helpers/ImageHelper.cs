namespace SuperShopManagement.Helpers
{
    // Saves and deletes uploaded images safely (products, company logo).
    public static class ImageHelper
    {
        private const long MaxBytes = 2 * 1024 * 1024; // 2 MB
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private static readonly string[] AllowedFolders = { "products", "company" };

        public static async Task<(string? Url, string? Error)> SaveImageAsync(
            IFormFile file, string webRootPath, string folderName)
        {
            if (!AllowedFolders.Contains(folderName))
                return (null, "Invalid upload folder.");

            if (file.Length == 0)
                return (null, "The image file is empty.");

            if (file.Length > MaxBytes)
                return (null, "The image must be 2 MB or smaller.");

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
                return (null, "Only JPG, PNG or WEBP images are allowed.");

            // Check the real content, because a file name can lie
            var header = new byte[12];
            using (var stream = file.OpenReadStream())
            {
                var read = await stream.ReadAsync(header.AsMemory(0, 12));
                if (read < 12 || !LooksLikeImage(header))
                    return (null, "This file is not a valid JPG, PNG or WEBP image.");
            }

            var folder = Path.Combine(webRootPath, "uploads", folderName);
            Directory.CreateDirectory(folder);

            var fileName = Guid.NewGuid().ToString("N") + ext;   // random name
            using (var fs = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
            {
                await file.CopyToAsync(fs);
            }

            return ($"/uploads/{folderName}/{fileName}", null);
        }

        public static void DeleteImage(string? url, string webRootPath, string folderName)
        {
            if (string.IsNullOrEmpty(url) || !AllowedFolders.Contains(folderName)) return;
            if (!url.StartsWith($"/uploads/{folderName}/")) return;

            // GetFileName strips any folder tricks like ../
            var path = Path.Combine(webRootPath, "uploads", folderName, Path.GetFileName(url));
            if (File.Exists(path)) File.Delete(path);
        }

        // The same safety checks as SaveImageAsync, without saving. Returns an error message, or null when fine.
        public static async Task<string?> ValidateAsync(IFormFile file, string folderName)
        {
            if (!AllowedFolders.Contains(folderName)) return "Invalid upload folder.";
            if (file.Length == 0) return "The image file is empty.";
            if (file.Length > MaxBytes) return "The image must be 2 MB or smaller.";

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext)) return "Only JPG, PNG or WEBP images are allowed.";

            var header = new byte[12];
            using var stream = file.OpenReadStream();
            var read = await stream.ReadAsync(header.AsMemory(0, 12));
            if (read < 12 || !LooksLikeImage(header)) return "This file is not a valid JPG, PNG or WEBP image.";
            return null;
        }

        // Kept so the Products code does not change
        public static Task<(string? Url, string? Error)> SaveProductImageAsync(IFormFile file, string webRootPath)
            => SaveImageAsync(file, webRootPath, "products");

        public static void DeleteProductImage(string? url, string webRootPath)
            => DeleteImage(url, webRootPath, "products");

        private static bool LooksLikeImage(byte[] h)
        {
            var jpeg = h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF;
            var png = h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47;
            var webp = h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F'
                    && h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P';
            return jpeg || png || webp;
        }
    }
}