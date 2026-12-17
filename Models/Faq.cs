using System.ComponentModel.DataAnnotations;

namespace Zapateria.Models
{
    public class Faq : BaseEntity
    {
        [Required(ErrorMessage = "Sual mütləqdir"), MaxLength(200)]
        public string Question { get; set; } = null!;
        [Required(ErrorMessage = "Cavab mütləqdir"), MaxLength(1500)]
        public string Answer { get; set; } = null!;
        [MaxLength(60), RegularExpression("[a-z0-9-]+", ErrorMessage = "Yalnız kiçik latın hərfləri, rəqəm və tire")]
        public string? Slug { get; set; }
        public int DisplayOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
