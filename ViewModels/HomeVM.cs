using Zapateria.Models;

namespace Zapateria.ViewModels
{
    public class HomeVM
    {
        public List<Slide> Slides { get; set; } = new();
        public List<Category> Categories { get; set; } = new();
        public List<ProductCardVM> Featured { get; set; } = new();
    }

    public class AboutVM
    {
        public string ValuesTitle { get; set; } = "";
        public List<CompanyValue> Values { get; set; } = new();
    }
}
