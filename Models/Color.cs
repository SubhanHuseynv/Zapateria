using System.ComponentModel.DataAnnotations;

namespace Zapateria.Models
{
    public class Color : BaseEntity
    {
        [Required(ErrorMessage = "Ad mütləqdir"), MaxLength(40)]
        public string Name { get; set; } = null!;
        [Required(ErrorMessage = "Açar mütləqdir"), MaxLength(30)]
        [RegularExpression("[a-z0-9-]+", ErrorMessage = "Yalnız kiçik latın hərfləri, rəqəm və tire")]
        public string Key { get; set; } = null!;
        [Required(ErrorMessage = "Rəng kodunu yazın (məs. #111111)"), RegularExpression("#[0-9a-fA-F]{6}", ErrorMessage = "HEX formatı: #RRGGBB")]
        public string Hex { get; set; } = "#000000";

        public List<ProductColor> ProductColors { get; set; } = new();
    }
}
