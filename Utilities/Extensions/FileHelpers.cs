using Zapateria.Utilities.Enums;

namespace Zapateria.Utilities.Extensions
{
    public static class FileHelpers
    {
        // İcazəli şəkil formatları. SVG və HTML qəsdən yoxdur: onların içində skript ola bilər (stored XSS).
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

        public static bool FileTypeValid(this IFormFile file, string type)
        {
            return file.ContentType.StartsWith(type, StringComparison.OrdinalIgnoreCase);
        }

        public static bool FileSizeValid(this IFormFile file, int size, FileSizes sizeType)
        {
            long limit = sizeType switch
            {
                FileSizes.KB => size * 1024L,
                FileSizes.MB => size * 1024L * 1024,
                FileSizes.GB => size * 1024L * 1024 * 1024,
                _ => 0
            };
            return file.Length <= limit;
        }

        // Faylın ilk baytlarına (magic bytes) görə əsl formatını tapır: brauzerin göndərdiyi
        // Content-Type və fayl adı saxtalaşdırıla bilər, məzmun isə yox.
        public static string? DetectImageExtension(this IFormFile file)
        {
            if (file.Length < 12) return null;
            Span<byte> h = stackalloc byte[12];
            using (var stream = file.OpenReadStream())
            {
                int read = 0;
                while (read < h.Length)
                {
                    int n = stream.Read(h[read..]);
                    if (n == 0) return null;
                    read += n;
                }
            }

            if (h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return ".jpg";
            if (h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47 && h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A) return ".png";
            if (h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F' && h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P') return ".webp";
            if (h[0] == 'G' && h[1] == 'I' && h[2] == 'F' && h[3] == '8' && (h[4] == '7' || h[4] == '9') && h[5] == 'a') return ".gif";
            return null;
        }

        // Şəkil yoxlaması: xəta varsa mətn qaytarır, yoxsa null
        public static string? ValidateImage(this IFormFile file, int maxMb = 2)
        {
            if (file.Length == 0) return "Fayl boşdur";
            if (!file.FileSizeValid(maxMb, FileSizes.MB)) return $"Şəklin ölçüsü {maxMb} MB-dan çox olmamalıdır";

            string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!file.FileTypeValid("image/") || !AllowedExtensions.Contains(ext))
                return "Yalnız JPG, PNG, WEBP və ya GIF şəkli yükləyin";

            string? real = file.DetectImageExtension();
            if (real is null) return "Fayl şəkil deyil və ya zədələnib";
            // .jpeg və .jpg eyni formatdır
            if (real != (ext == ".jpeg" ? ".jpg" : ext)) return "Faylın uzantısı məzmunu ilə uyğun gəlmir";
            return null;
        }

        public static async Task<string> CreateFileAsync(this IFormFile file, params string[] roots)
        {
            // Uzantı fayl adından yox, məzmundan götürülür; şəkil olmayan fayl heç vaxt diskə yazılmır
            string ext = file.DetectImageExtension()
                ?? throw new InvalidOperationException("Yüklənən fayl icazəli şəkil formatında deyil.");
            string fileName = string.Concat(Guid.NewGuid(), ext);
            string folder = Path.Combine(roots);
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, fileName);

            using (FileStream stream = new FileStream(path, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }
            return fileName;
        }

        public static void DeleteFile(this string? fileName, params string[] roots)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return;
            // Fayl adında qovluq ayırıcısı ola bilməz: "../" ilə başqa qovluqdakı faylı silməyin qarşısı alınır
            if (fileName != Path.GetFileName(fileName)) return;
            string path = Path.Combine(Path.Combine(roots), fileName);
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Fayl həmin an oxunursa (Windows) silinmir: artıq qalan şəkil admin əməliyyatını pozmamalıdır
            }
        }
    }
}
