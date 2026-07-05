using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EliteStroy.Bot.Bot;

public sealed class BotWorker : BackgroundService
{
    private readonly TelegramApiClient _telegram;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<BotWorker> _logger;
    private long _offset;

    public BotWorker(TelegramApiClient telegram, IServiceScopeFactory scopeFactory, ILogger<BotWorker> logger)
    {
        _telegram = telegram;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("EliteStroy Bot started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var updates = await _telegram.GetUpdatesAsync(_offset, stoppingToken);

                foreach (var update in updates)
                {
                    _offset = Math.Max(_offset, update.UpdateId + 1);

                    using var scope = _scopeFactory.CreateScope();
                    var router = scope.ServiceProvider.GetRequiredService<UpdateRouter>();
                    await router.HandleAsync(update, stoppingToken);
                }
            }
            catch (TaskCanceledException)
            {
                // Normal shutdown.
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Polling failed");
                await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
            }
        }
    }
}
