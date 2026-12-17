using Zapateria.Models;

namespace Zapateria.ViewModels
{
    public class BlogListVM
    {
        public List<Blog> Blogs { get; set; } = new();
        public int Page { get; set; }
        public int TotalPages { get; set; }
    }

    public class BlogDetailVM
    {
        public Blog Blog { get; set; } = null!;
        public List<Blog> Others { get; set; } = new();
    }
}
