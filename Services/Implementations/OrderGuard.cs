using Microsoft.Extensions.Caching.Memory;

namespace Zapateria.Services.Implementations
{
    // "Sifariş ver" düyməsinə iki dəfə basılsa və ya brauzer sorğunu təkrarlasa, ikinci sifariş yaranmır:
    // eyni forma və eyni səbət üçün 10 dəqiqə ərzində ilk sifarişin nömrəsi qaytarılır.
    public sealed class OrderGuard : IDisposable
    {
        private readonly MemoryCache _cache = new(new MemoryCacheOptions());
        private readonly object _gate = new();

        public async Task<int> RunOnceAsync(string? key, Func<Task<int>> create)
        {
            if (string.IsNullOrEmpty(key)) return await create();

            Lazy<Task<int>> entry;
            lock (_gate)
            {
                if (!_cache.TryGetValue(key, out entry!))
                    _cache.Set(key, entry = new Lazy<Task<int>>(create), TimeSpan.FromMinutes(10));
            }
            try
            {
                return await entry.Value;
            }
            catch
            {
                _cache.Remove(key); // uğursuz oldusa müştəri yenidən cəhd edə bilsin
                throw;
            }
        }

        public void Dispose() => _cache.Dispose();
    }
}
