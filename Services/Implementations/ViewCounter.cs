using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;

namespace Zapateria.Services.Implementations
{
    // Məhsul baxışları yaddaşda sayılır və 30 saniyədən bir toplu yazılır.
    // Əvvəl hər baxış bazaya ayrıca UPDATE göndərirdi: populyar məhsulda sorğular bir-birini gözləyirdi.
    public sealed class ViewCounter : BackgroundService
    {
        private readonly ConcurrentDictionary<int, int> _views = new();
        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<ViewCounter> _logger;

        public ViewCounter(IServiceScopeFactory scopes, ILogger<ViewCounter> logger)
        {
            _scopes = scopes;
            _logger = logger;
        }

        public void Add(int productId) => _views.AddOrUpdate(productId, 1, (_, n) => n + 1);

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
            try
            {
                while (await timer.WaitForNextTickAsync(stoppingToken)) await FlushAsync();
            }
            catch (OperationCanceledException) { }
            await FlushAsync(); // server dayananda sonuncu baxışlar itməsin
        }

        private async Task FlushAsync()
        {
            if (_views.IsEmpty) return;
            try
            {
                using var scope = _scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                foreach (int id in _views.Keys.ToList())
                {
                    if (!_views.TryRemove(id, out int count)) continue;
                    try
                    {
                        await db.Products.Where(p => p.Id == id)
                            .ExecuteUpdateAsync(s => s.SetProperty(p => p.ViewCount, p => p.ViewCount + count));
                    }
                    catch
                    {
                        _views.AddOrUpdate(id, count, (_, n) => n + count); // növbəti dəfə yenidən yazılacaq
                        throw;
                    }
                }
            }
            catch (Exception ex)
            {
                // Sayğac xətası saytı dayandırmamalıdır
                _logger.LogWarning(ex, "Baxış sayları yazılmadı, sonra yenidən cəhd ediləcək");
            }
        }
    }
}
