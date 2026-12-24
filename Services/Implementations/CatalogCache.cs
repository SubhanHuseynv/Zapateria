using Microsoft.Extensions.Caching.Memory;

namespace Zapateria.Services.Implementations
{
    // Saytın hər səhifədə təkrar oxuduğu məlumat (parametrlər, menyu, ana səhifə, kataloq) yaddaşda saxlanılır.
    // - Admin nəyisə dəyişəndə AppDbContext.SaveChanges Invalidate() çağırır: dəyişiklik saytda dərhal görünür.
    // - Birbaşa bazada edilən dəyişiklik ən geci 1 dəqiqəyə görünür.
    // - Baza cavab vermirsə, son düzgün variant (6 saata qədər) göstərilir: sayt açıq qalır, sifariş isə bərpanı gözləyir.
    // - Saxlanan obyektlər bütün sorğular üçün ortaqdır, onları dəyişmək olmaz (yalnız AsNoTracking ilə oxuyun).
    public sealed class CatalogCache : IDisposable
    {
        private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan LastGoodTtl = TimeSpan.FromHours(6);
        private static readonly TimeSpan RetryAfterFailure = TimeSpan.FromSeconds(5);

        private readonly MemoryCache _cache = new(new MemoryCacheOptions { SizeLimit = 1000 });
        private readonly MemoryCache _lastGood = new(new MemoryCacheOptions { SizeLimit = 2000 });
        private readonly ILogger<CatalogCache> _logger;
        private readonly object _gate = new();
        private long _version;
        private long _downUntil; // bu ana qədər bazaya yeni cəhd edilmir (köhnə variant varsa)

        public CatalogCache(ILogger<CatalogCache> logger)
        {
            _logger = logger;
        }

        public void Invalidate() => Interlocked.Increment(ref _version);

        // Eyni məlumatı eyni anda istəyən sorğulardan bazaya yalnız biri gedir, qalanları onun nəticəsini gözləyir.
        // fallback: heç vaxt oxunmayıbsa və baza işləmirsə qaytarılan dəyər (verilməyibsə xəta atılır).
        public async Task<T> GetAsync<T>(string key, Func<Task<T>> load, T? fallback = null) where T : class
        {
            string fullKey = Interlocked.Read(ref _version) + ":" + key;
            Lazy<Task<T>> entry;
            lock (_gate)
            {
                if (!_cache.TryGetValue(fullKey, out entry!))
                {
                    if (Environment.TickCount64 < Interlocked.Read(ref _downUntil) && LastGood(key, fallback) is T stale) return stale;
                    entry = new Lazy<Task<T>>(load);
                    Set(_cache, fullKey, entry, Ttl);
                }
            }
            try
            {
                bool first = !entry.IsValueCreated;
                T value = await entry.Value;
                if (first) Set(_lastGood, key, value, LastGoodTtl);
                return value;
            }
            catch (Exception ex)
            {
                lock (_gate)
                {
                    if (_cache.TryGetValue(fullKey, out Lazy<Task<T>>? current) && ReferenceEquals(current, entry)) _cache.Remove(fullKey);
                }
                Interlocked.Exchange(ref _downUntil, Environment.TickCount64 + (long)RetryAfterFailure.TotalMilliseconds);
                if (LastGood(key, fallback) is not T stale) throw;
                _logger.LogWarning("Baza oxunmadı, “{Key}” üçün yaddaşdakı son variant göstərilir: {Message}", key, ex.GetBaseException().Message);
                return stale;
            }
        }

        private T? LastGood<T>(string key, T? fallback) where T : class =>
            _lastGood.TryGetValue(key, out T? value) ? value : fallback;

        private static void Set(MemoryCache cache, string key, object entry, TimeSpan ttl) =>
            cache.Set(key, entry, new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl, Size = 1 });

        public void Dispose()
        {
            _cache.Dispose();
            _lastGood.Dispose();
        }
    }
}
