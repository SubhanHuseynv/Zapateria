using System.ComponentModel.DataAnnotations;

namespace Zapateria.Areas.Admin.ViewModels
{
    public class LoginVM
    {
        [Required(ErrorMessage = "E-poçt daxil edin"), MaxLength(256, ErrorMessage = "E-poçt düzgün deyil")]
        [RegularExpression(@"[^\s\p{C}@]+@[^\s\p{C}@]+", ErrorMessage = "E-poçt düzgün deyil")]
        public string Email { get; set; } = "";
        [Required(ErrorMessage = "Parol daxil edin"), MaxLength(200, ErrorMessage = "Parol çox uzundur"), DataType(DataType.Password)]
        public string Password { get; set; } = "";
        public bool RememberMe { get; set; }
        public string? ReturnUrl { get; set; }
    }

    public class LoginCodeVM
    {
        [Required(ErrorMessage = "Kodu daxil edin"), MaxLength(40, ErrorMessage = "Kod düzgün deyil")]
        public string Code { get; set; } = "";
        public bool RememberMe { get; set; }
        public string? ReturnUrl { get; set; }
    }

    public class TwoFactorVM
    {
        public bool Enabled { get; set; }
        public string Key { get; set; } = "";
        public string AppLink { get; set; } = "";
        public int RecoveryCodesLeft { get; set; }
        public List<string> RecoveryCodes { get; set; } = new();
    }

    public class ChangePasswordVM
    {
        [Required(ErrorMessage = "Cari parolu daxil edin"), DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = "";
        [Required(ErrorMessage = "Yeni parolu daxil edin"), MinLength(12, ErrorMessage = "Ən azı 12 simvol"), MaxLength(200, ErrorMessage = "Ən çox 200 simvol"), DataType(DataType.Password)]
        public string NewPassword { get; set; } = "";
        [Compare(nameof(NewPassword), ErrorMessage = "Parollar uyğun gəlmir"), DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = "";
    }
}
