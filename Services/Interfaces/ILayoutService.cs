namespace Zapateria.Services.Interfaces
{
    public interface ILayoutService
    {
        Task<Dictionary<string, string>> GetSettingAsync();
        Task<List<Zapateria.Models.Category>> GetMenuCategoriesAsync();
    }
}
