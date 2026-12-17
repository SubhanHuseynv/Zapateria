using System.ComponentModel.DataAnnotations;

namespace Zapateria.Models
{
    public class Size : BaseEntity
    {
        [Range(30, 50, ErrorMessage = "EU ölçü 30–50 arasında olmalıdır")]
        public int Eu { get; set; }

        public List<ProductSize> ProductSizes { get; set; } = new();
    }
}
