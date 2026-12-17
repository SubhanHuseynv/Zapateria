using Zapateria.Utilities.Enums;

namespace Zapateria.Utilities.Extensions
{
    public static class FileHelpers
    {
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

        // Şəkil yoxlaması: xəta varsa mətn qaytarır, yoxsa null
        public static string? ValidateImage(this IFormFile file, int maxMb = 2)
        {
            if (!file.FileTypeValid("image/")) return "Yalnız şəkil faylı yükləyin";
            if (!file.FileSizeValid(maxMb, FileSizes.MB)) return $"Şəklin ölçüsü {maxMb} MB-dan çox olmamalıdır";
            return null;
        }

        public static async Task<string> CreateFileAsync(this IFormFile file, params string[] roots)
        {
            string fileName = string.Concat(Guid.NewGuid(), Path.GetExtension(file.FileName).ToLowerInvariant());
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
            string path = Path.Combine(Path.Combine(roots), fileName);
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
