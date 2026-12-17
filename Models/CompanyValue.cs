using System.ComponentModel.DataAnnotations;

namespace Zapateria.Models
{
    // "Haqqımızda" səhifəsindəki "Dəyərlərimiz" bloku
    public class CompanyValue : BaseEntity
    {
        [Required(ErrorMessage = "Dəyər mütləqdir"), MaxLength(80)]
        public string Title { get; set; } = null!;
        public int DisplayOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
