using EliteStroy.Bot.Bot;
using EliteStroy.Bot.Data;
using EliteStroy.Bot.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureAppConfiguration(config =>
    {
        config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
    })
    .ConfigureServices((context, services) =>
    {
        var connectionString = context.Configuration.GetConnectionString("Default")
            ?? "Data Source=elitestroy.db";

        services.AddDbContext<EliteStroyDbContext>(options =>
            options.UseSqlite(connectionString));

        services.AddHttpClient<TelegramApiClient>();
        services.AddScoped<ReportService>();
        services.AddScoped<UpdateRouter>();
        services.AddHostedService<BotWorker>();
    })
    .ConfigureLogging(logging =>
    {
        logging.ClearProviders();
        logging.AddConsole();
    })
    .Build();

using (var scope = host.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EliteStroyDbContext>();
    await db.Database.EnsureCreatedAsync();
}

await host.RunAsync();
