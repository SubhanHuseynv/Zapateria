using System.ComponentModel.DataAnnotations;

namespace Zapateria.ViewModels
{
    public class ContactVM
    {
        [Required(ErrorMessage = "Adınızı yazın"), MaxLength(100, ErrorMessage = "Ən çox 100 simvol")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Telefon nömrəsini yazın")]
        [RegularExpression(@"^\+?[0-9 ()\-]{9,30}$", ErrorMessage = "Telefon nömrəsi düzgün deyil (məs. 055 123 45 67)")]
        public string Phone { get; set; } = "";

        [EmailAddress(ErrorMessage = "E-poçt ünvanı düzgün deyil"), MaxLength(150, ErrorMessage = "Ən çox 150 simvol")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Mesajınızı yazın"), MinLength(5, ErrorMessage = "Mesaj çox qısadır"), MaxLength(2000, ErrorMessage = "Ən çox 2000 simvol")]
        public string Message { get; set; } = "";

        // Bot tələsi: insan bu gizli sahəni görmür və doldurmur
        public string? Website { get; set; }
    }
}
