using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Services.Interfaces;
using Zapateria.Utilities.Helpers;

namespace Zapateria.Services.Implementations
{
    public class LayoutService : ILayoutService
    {
        private readonly AppDbContext _context;
        private Dictionary<string, string>? _cache; // bir sorğu ərzində bir dəfə oxunur

        public LayoutService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Dictionary<string, string>> GetSettingAsync()
        {
            if (_cache != null) return _cache;
            var fromDb = await _context.Settings.AsNoTracking().ToDictionaryAsync(s => s.Key, s => s.Value);
            // Bazada olmayan açar üçün standart dəyər qaytarılır
            _cache = new Dictionary<string, string>(SettingKeys.Defaults);
            foreach (var kv in fromDb) _cache[kv.Key] = kv.Value;
            return _cache;
        }
    }
}
