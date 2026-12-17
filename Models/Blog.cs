using System.ComponentModel.DataAnnotations;

namespace Zapateria.Models
{
    public class Blog : BaseEntity
    {
        [Required(ErrorMessage = "Başlıq mütləqdir"), MaxLength(150)]
        public string Title { get; set; } = null!;
        [Required(ErrorMessage = "Qısa mətn mütləqdir"), MaxLength(300)]
        public string Excerpt { get; set; } = null!;
        [Required(ErrorMessage = "Məzmun mütləqdir")]
        public string Content { get; set; } = null!;
        [DataType(DataType.Date)]
        public DateTime PublishedAt { get; set; } = DateTime.Today;
        public string Image { get; set; } = null!;
        public bool IsActive { get; set; } = true;
    }
}
