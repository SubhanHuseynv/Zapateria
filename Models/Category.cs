using System.ComponentModel.DataAnnotations;

namespace Zapateria.Models
{
    // Kateqoriyalar saytın menyusuna bağlıdır: Kişi/Qadın (gender), İdman/Klassik (style).
    // Yalnız redaktə olunur, filtr açarı dəyişdirilmir.
    public class Category : BaseEntity
    {
        [Required(ErrorMessage = "Ad mütləqdir"), MaxLength(60)]
        public string Name { get; set; } = null!;
        public string FilterKey { get; set; } = null!;   // "gender" və ya "style"
        public string FilterValue { get; set; } = null!; // "men", "women", "sport", "classic"
        public int DisplayOrder { get; set; }
        public string Image { get; set; } = null!;
        public bool IsActive { get; set; } = true;

        public List<Product> Products { get; set; } = new();

        public string FilterQuery => $"{FilterKey}={FilterValue}";
    }
}
