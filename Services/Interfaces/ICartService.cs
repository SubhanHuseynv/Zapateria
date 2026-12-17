using Zapateria.ViewModels;

namespace Zapateria.Services.Interfaces
{
    public interface ICartService
    {
        // Səbətdəki ümumi say (header üçün, bazaya sorğu göndərmir)
        int Count();

        // Məhsulu yoxlayıb əlavə edir; xəta varsa mətnini qaytarır, uğurludursa null
        Task<string?> AddAsync(int productId, int size, int? colorId, int quantity);
        void Update(string key, int quantity);
        void Remove(string key);
        void Clear();

        // Səbəti bazadakı aktual qiymət və stokla qurur
        Task<CartVM> BuildAsync();
    }
}
