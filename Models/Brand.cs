using System.ComponentModel.DataAnnotations;

namespace Zapateria.Models
{
    public class Brand : BaseEntity
    {
        [Required(ErrorMessage = "Ad mütləqdir"), MaxLength(60)]
        public string Name { get; set; } = null!;
        [Required(ErrorMessage = "Ölkə seçin"), MaxLength(2)]
        public string Origin { get; set; } = "IT";
        public Country? Country { get; set; }
        public string? Logo { get; set; }
        public bool IsActive { get; set; } = true;

        public List<Product> Products { get; set; } = new();
    }
}
