namespace Zapateria.Areas.Admin.ViewModels
{
    public class DashboardVM
    {
        public int ActiveProducts { get; set; }
        public int TotalProducts { get; set; }
        public int InStock { get; set; }
        public int OnSale { get; set; }
        public int SoldOut { get; set; }
        public int Brands { get; set; }
        public int Blogs { get; set; }
        public int NewOrders { get; set; }
        public decimal MonthRevenue { get; set; }
        public List<(string Name, int Count)> ByBrand { get; set; } = new();
        public List<(string Name, int Count)> ByCategory { get; set; } = new();
        public List<OutOfStockRow> OutOfStock { get; set; } = new();
    }

    public class OutOfStockRow
    {
        public int Id { get; set; }
        public string Sku { get; set; } = "";
        public string Name { get; set; } = "";
        public List<int> Sizes { get; set; } = new();
        public bool All { get; set; }
    }
}
