using System.ComponentModel.DataAnnotations;

namespace Zapateria.Areas.Admin.ViewModels
{
    public class LoginVM
    {
        [Required(ErrorMessage = "E-poçt daxil edin"), EmailAddress(ErrorMessage = "E-poçt düzgün deyil")]
        public string Email { get; set; } = "";
        [Required(ErrorMessage = "Parol daxil edin"), DataType(DataType.Password)]
        public string Password { get; set; } = "";
        public bool RememberMe { get; set; }
        public string? ReturnUrl { get; set; }
    }

    public class ChangePasswordVM
    {
        [Required(ErrorMessage = "Cari parolu daxil edin"), DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = "";
        [Required(ErrorMessage = "Yeni parolu daxil edin"), MinLength(8, ErrorMessage = "Ən azı 8 simvol"), DataType(DataType.Password)]
        public string NewPassword { get; set; } = "";
        [Compare(nameof(NewPassword), ErrorMessage = "Parollar uyğun gəlmir"), DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = "";
    }
}
