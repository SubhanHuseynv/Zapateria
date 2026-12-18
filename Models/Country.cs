using System.ComponentModel.DataAnnotations;

namespace Zapateria.Models
{
    // İstehsal ölkəsi. Brend və məhsul ölkəni 2 hərfli kodla (Origin → Code) saxlayır; bazada xarici açarla bağlıdır.
    public class Country : BaseEntity
    {
        [Required(ErrorMessage = "Kod mütləqdir."), RegularExpression("[A-Za-z]{2}", ErrorMessage = "Kod 2 latın hərfindən ibarət olmalıdır (məs. IT).")]
        public string Code { get; set; } = null!;
        [Required(ErrorMessage = "Ad mütləqdir."), MaxLength(60, ErrorMessage = "Ad 60 simvoldan uzun ola bilməz.")]
        public string Name { get; set; } = null!;
        public bool IsActive { get; set; } = true;
    }
}
