using AnalyticsApi.Services;

namespace AnalyticsApi.Workers
{
    public class DashboardWarmCacheWorker : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IConfiguration _config;
        private readonly ILogger<DashboardWarmCacheWorker> _logger;

        public DashboardWarmCacheWorker(
            IServiceProvider serviceProvider,
            IConfiguration config,
            ILogger<DashboardWarmCacheWorker> logger)
        {
            _serviceProvider = serviceProvider;
            _config = config;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var intervalSeconds = _config.GetValue<int>("Cache:WarmIntervalSeconds", 120);
            var warmDays = _config.GetValue<int>("Cache:WarmDays", 7);

            // Warm ngay khi start
            await WarmOnce(warmDays, stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(intervalSeconds), stoppingToken);
                    await WarmOnce(warmDays, stoppingToken);
                }
                catch (TaskCanceledException)
                {
                    // app shutting down
                }
            }
        }

        private async Task WarmOnce(int warmDays, CancellationToken ct)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var analytics = scope.ServiceProvider.GetRequiredService<AnalyticsService>();

                var to = DateTime.UtcNow;
                var from = to.AddDays(-warmDays);

                await analytics.WarmDashboardAsync(from, to);

                _logger.LogInformation("Warm dashboard cache OK. Range {from} -> {to}",
                    from.ToString("O"), to.ToString("O"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Warm dashboard cache FAILED");
            }
        }
    }
}