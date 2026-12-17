using System.ComponentModel.DataAnnotations;

namespace Zapateria.Models
{
    public class Material : BaseEntity
    {
        [Required(ErrorMessage = "Ad mütləqdir."), MaxLength(100, ErrorMessage = "Ad 100 simvoldan uzun ola bilməz.")]
        public string Name { get; set; } = null!;
        [MaxLength(500, ErrorMessage = "Təsvir 500 simvoldan uzun ola bilməz.")]
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;

        public List<Product> Products { get; set; } = new();
    }
}
