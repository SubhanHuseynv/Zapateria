using System.ComponentModel.DataAnnotations;

namespace Zapateria.Models
{
    public class Slide : BaseEntity
    {
        [MaxLength(80)]
        public string? Eyebrow { get; set; }
        [Required(ErrorMessage = "Başlıq mütləqdir"), MaxLength(60)]
        public string Title { get; set; } = null!;
        public string TitleLang { get; set; } = "az";
        public string? Text { get; set; }
        public string? Button1Text { get; set; }
        public string? Button1Url { get; set; }
        public string? Button2Text { get; set; }
        public string? Button2Url { get; set; }
        public string Image { get; set; } = null!;
        public int DisplayOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
