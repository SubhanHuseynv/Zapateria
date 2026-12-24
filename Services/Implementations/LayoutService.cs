using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Services.Interfaces;
using Zapateria.Utilities.Helpers;

namespace Zapateria.Services.Implementations
{
    public class LayoutService : ILayoutService
    {
        private readonly AppDbContext _context;
        private readonly CatalogCache _cache;

        public LayoutService(AppDbContext context, CatalogCache cache)
        {
            _context = context;
            _cache = cache;
        }

        public Task<Dictionary<string, string>> GetSettingAsync() => _cache.GetAsync("settings", async () =>
        {
            var fromDb = await _context.Settings.AsNoTracking().ToDictionaryAsync(s => s.Key, s => s.Value);
            // Bazada olmayan açar üçün standart dəyər qaytarılır
            var settings = new Dictionary<string, string>(SettingKeys.Defaults);
            foreach (var kv in fromDb) settings[kv.Key] = kv.Value;
            return settings;
        }, new Dictionary<string, string>(SettingKeys.Defaults));

        // Menyu və footer üçün aktiv kateqoriyalar (Admin → Kateqoriyalar-dakı ad və sıra ilə)
        public Task<List<Category>> GetMenuCategoriesAsync() => _cache.GetAsync("menu", () =>
            _context.Categories.AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Id)
                .ToListAsync(), new List<Category>());
    }
}
