using EliteStroy.Bot.Models;
using EliteStroy.Bot.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text;

namespace EliteStroy.Bot.Bot;

public sealed class UpdateRouter
{
    private readonly TelegramApiClient _telegram;
    private readonly ReportService _reports;
    private readonly IConfiguration _configuration;
    private readonly ILogger<UpdateRouter> _logger;

    public UpdateRouter(
        TelegramApiClient telegram,
        ReportService reports,
        IConfiguration configuration,
        ILogger<UpdateRouter> logger)
    {
        _telegram = telegram;
        _reports = reports;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task HandleAsync(TelegramUpdate update, CancellationToken cancellationToken)
    {
        if (update.Message is not null)
        {
            await HandleMessageAsync(update.Message, cancellationToken);
        }
    }

    private async Task HandleMessageAsync(TelegramMessage message, CancellationToken cancellationToken)
    {
        var chatId = message.Chat.Id;
        var user = message.From;
        if (user is null)
        {
            return;
        }

        var text = (message.Text ?? message.Caption ?? string.Empty).Trim();
        var fullName = $"{user.FirstName} {user.LastName}".Trim();
        var isAdmin = IsAdmin(user.Id);

        var profile = await _reports.UpsertUserAsync(user.Id, fullName, isAdmin, cancellationToken);
        var keyboard = profile.Role == UserRole.Admin ? Keyboards.AdminMenu() : Keyboards.ClientMenu();

        if (string.IsNullOrWhiteSpace(text) && message.Photo is null)
        {
            await _telegram.SendMessageAsync(chatId, "Я получил сообщение, но не понял команду. Нажмите /help.", keyboard, cancellationToken);
            return;
        }

        if (text.Equals("/start", StringComparison.OrdinalIgnoreCase))
        {
            await SendStartAsync(chatId, profile.Role, keyboard, cancellationToken);
            return;
        }

        if (text.Equals("/help", StringComparison.OrdinalIgnoreCase) || text.Equals("🛠 Инструкция админа", StringComparison.OrdinalIgnoreCase))
        {
            await SendHelpAsync(chatId, profile.Role, keyboard, cancellationToken);
            return;
        }

        if (text.Equals("/demo", StringComparison.OrdinalIgnoreCase))
        {
            var obj = await _reports.GetOrCreateDemoObjectAsync(user.Id, cancellationToken);
            await _telegram.SendMessageAsync(chatId, FormatObject(obj), keyboard, cancellationToken);
            return;
        }

        if (text.Equals("🏠 Мой объект", StringComparison.OrdinalIgnoreCase))
        {
            await SendObjectAsync(chatId, user.Id, keyboard, cancellationToken);
            return;
        }

        if (text.Equals("📍 Текущий этап", StringComparison.OrdinalIgnoreCase))
        {
            await SendStageAsync(chatId, user.Id, keyboard, cancellationToken);
            return;
        }

        if (text.Equals("📋 Отчет за сегодня", StringComparison.OrdinalIgnoreCase))
        {
            await SendTodayReportAsync(chatId, user.Id, keyboard, cancellationToken);
            return;
        }

        if (text.Equals("🖼 Последний фотоотчет", StringComparison.OrdinalIgnoreCase))
        {
            await SendLatestPhotoReportAsync(chatId, user.Id, keyboard, cancellationToken);
            return;
        }

        if (text.Equals("💬 Связаться с менеджером", StringComparison.OrdinalIgnoreCase))
        {
            var managerPhone = _configuration["Company:ManagerPhone"] ?? "+7 900 000-00-00";
            var managerTelegram = _configuration["Company:ManagerTelegram"] ?? "@elitestroy_manager";
            await _telegram.SendMessageAsync(chatId,
                $"<b>Менеджер EliteStroy</b>\nТелефон: {Escape(managerPhone)}\nTelegram: {Escape(managerTelegram)}",
                keyboard,
                cancellationToken);
            return;
        }

        if (text.Equals("📊 Объекты", StringComparison.OrdinalIgnoreCase) && profile.Role == UserRole.Admin)
        {
            await SendObjectsForAdminAsync(chatId, keyboard, cancellationToken);
            return;
        }

        if (text.StartsWith("/report", StringComparison.OrdinalIgnoreCase))
        {
            await HandleReportCommandAsync(chatId, text, message, profile.Role, keyboard, cancellationToken);
            return;
        }

        if (text.StartsWith("/stage", StringComparison.OrdinalIgnoreCase))
        {
            await HandleStageCommandAsync(chatId, text, profile.Role, keyboard, cancellationToken);
            return;
        }

        await _telegram.SendMessageAsync(chatId,
            "Команда не распознана. Нажмите /help или выберите пункт меню.",
            keyboard,
            cancellationToken);
    }

    private async Task SendStartAsync(long chatId, string role, object keyboard, CancellationToken cancellationToken)
    {
        var roleText = role == UserRole.Admin ? "администратор" : "клиент";
        var text =
            "<b>EliteStroy Bot</b>\n\n" +
            $"Вы вошли как: <b>{roleText}</b>.\n\n" +
            "Бот помогает клиенту следить за строительством дома: этапы, ежедневные отчеты и фотоотчеты — в одном месте.\n\n" +
            "Для теста нажмите /demo, чтобы создать демонстрационный объект.";

        await _telegram.SendMessageAsync(chatId, text, keyboard, cancellationToken);
    }

    private async Task SendHelpAsync(long chatId, string role, object keyboard, CancellationToken cancellationToken)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<b>Команды EliteStroy Bot</b>");
        sb.AppendLine();
        sb.AppendLine("<b>Клиент:</b>");
        sb.AppendLine("/start — открыть меню");
        sb.AppendLine("/demo — создать демо-объект");
        sb.AppendLine("🏠 Мой объект — посмотреть объект");
        sb.AppendLine("📋 Отчет за сегодня — посмотреть отчет");
        sb.AppendLine("🖼 Последний фотоотчет — посмотреть фотоотчет");

        if (role == UserRole.Admin)
        {
            sb.AppendLine();
            sb.AppendLine("<b>Администратор:</b>");
            sb.AppendLine("/report TELEGRAM_ID|Этап|Что сделали|Что дальше");
            sb.AppendLine("/stage TELEGRAM_ID|Новый этап");
            sb.AppendLine();
            sb.AppendLine("<b>Фотоотчет:</b>");
            sb.AppendLine("Отправьте фото с подписью:");
            sb.AppendLine("/report TELEGRAM_ID|Шпаклевка|Сегодня нанесли первый слой|Завтра шлифовка");
        }

        await _telegram.SendMessageAsync(chatId, sb.ToString(), keyboard, cancellationToken);
    }

    private async Task SendObjectAsync(long chatId, long telegramUserId, object keyboard, CancellationToken cancellationToken)
    {
        var obj = await _reports.GetClientObjectAsync(telegramUserId, cancellationToken);
        if (obj is null)
        {
            await _telegram.SendMessageAsync(chatId,
                "Объект пока не найден. Для демонстрации нажмите /demo.",
                keyboard,
                cancellationToken);
            return;
        }

        await _telegram.SendMessageAsync(chatId, FormatObject(obj), keyboard, cancellationToken);
    }

    private async Task SendStageAsync(long chatId, long telegramUserId, object keyboard, CancellationToken cancellationToken)
    {
        var obj = await _reports.GetClientObjectAsync(telegramUserId, cancellationToken);
        if (obj is null)
        {
            await _telegram.SendMessageAsync(chatId, "Этап не найден. Для демонстрации нажмите /demo.", keyboard, cancellationToken);
            return;
        }

        await _telegram.SendMessageAsync(chatId,
            $"<b>Текущий этап:</b> {Escape(obj.CurrentStage)}\n<b>Статус:</b> {Escape(obj.Status)}",
            keyboard,
            cancellationToken);
    }

    private async Task SendTodayReportAsync(long chatId, long telegramUserId, object keyboard, CancellationToken cancellationToken)
    {
        var report = await _reports.GetTodayReportAsync(telegramUserId, cancellationToken)
            ?? await _reports.GetLatestReportAsync(telegramUserId, cancellationToken);

        if (report is null)
        {
            await _telegram.SendMessageAsync(chatId, "Отчетов пока нет. Для демонстрации нажмите /demo.", keyboard, cancellationToken);
            return;
        }

        var text = FormatReport(report);
        if (!string.IsNullOrWhiteSpace(report.PhotoFileId))
        {
            await _telegram.SendPhotoAsync(chatId, report.PhotoFileId, text, keyboard, cancellationToken);
        }
        else
        {
            await _telegram.SendMessageAsync(chatId, text, keyboard, cancellationToken);
        }
    }

    private async Task SendLatestPhotoReportAsync(long chatId, long telegramUserId, object keyboard, CancellationToken cancellationToken)
    {
        var report = await _reports.GetLatestReportAsync(telegramUserId, cancellationToken);
        if (report is null || string.IsNullOrWhiteSpace(report.PhotoFileId))
        {
            await _telegram.SendMessageAsync(chatId,
                "Фотоотчета пока нет. Когда администратор добавит фото, оно появится здесь.",
                keyboard,
                cancellationToken);
            return;
        }

        await _telegram.SendPhotoAsync(chatId, report.PhotoFileId, FormatReport(report), keyboard, cancellationToken);
    }

    private async Task SendObjectsForAdminAsync(long chatId, object keyboard, CancellationToken cancellationToken)
    {
        var objects = await _reports.GetAllObjectsAsync(cancellationToken);
        if (objects.Count == 0)
        {
            await _telegram.SendMessageAsync(chatId, "Пока нет объектов. Клиент может создать демо через /demo.", keyboard, cancellationToken);
            return;
        }

        var sb = new StringBuilder();
        sb.AppendLine("<b>Объекты EliteStroy</b>");
        sb.AppendLine();
        foreach (var obj in objects)
        {
            sb.AppendLine($"<b>{Escape(obj.Title)}</b>");
            sb.AppendLine($"Клиент Telegram ID: <code>{obj.ClientTelegramUserId}</code>");
            sb.AppendLine($"Этап: {Escape(obj.CurrentStage)}");
            sb.AppendLine();
        }

        await _telegram.SendMessageAsync(chatId, sb.ToString(), keyboard, cancellationToken);
    }

    private async Task HandleReportCommandAsync(long chatId, string text, TelegramMessage message, string role, object keyboard, CancellationToken cancellationToken)
    {
        if (role != UserRole.Admin)
        {
            await _telegram.SendMessageAsync(chatId, "Добавлять отчеты может только администратор.", keyboard, cancellationToken);
            return;
        }

        var payload = text.Replace("/report", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
        var parts = payload.Split('|', StringSplitOptions.TrimEntries);

        if (parts.Length < 4 || !long.TryParse(parts[0], out var clientId))
        {
            await _telegram.SendMessageAsync(chatId,
                "Неверный формат. Используйте:\n<code>/report TELEGRAM_ID|Этап|Что сделали|Что дальше</code>",
                keyboard,
                cancellationToken);
            return;
        }

        var photoFileId = message.Photo?.OrderByDescending(x => x.Width * x.Height).FirstOrDefault()?.FileId;
        var report = await _reports.AddReportAsync(clientId, parts[1], parts[2], parts[3], photoFileId, cancellationToken);

        await _telegram.SendMessageAsync(chatId,
            "✅ Отчет добавлен.\n\n" + FormatReport(report),
            keyboard,
            cancellationToken);
    }

    private async Task HandleStageCommandAsync(long chatId, string text, string role, object keyboard, CancellationToken cancellationToken)
    {
        if (role != UserRole.Admin)
        {
            await _telegram.SendMessageAsync(chatId, "Менять этап может только администратор.", keyboard, cancellationToken);
            return;
        }

        var payload = text.Replace("/stage", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
        var parts = payload.Split('|', StringSplitOptions.TrimEntries);

        if (parts.Length < 2 || !long.TryParse(parts[0], out var clientId))
        {
            await _telegram.SendMessageAsync(chatId,
                "Неверный формат. Используйте:\n<code>/stage TELEGRAM_ID|Новый этап</code>",
                keyboard,
                cancellationToken);
            return;
        }

        await _reports.SetStageAsync(clientId, parts[1], cancellationToken);
        await _telegram.SendMessageAsync(chatId, $"✅ Этап обновлен: <b>{Escape(parts[1])}</b>", keyboard, cancellationToken);
    }

    private bool IsAdmin(long telegramUserId)
    {
        var ids = _configuration.GetSection("Bot:AdminTelegramIds").Get<long[]>() ?? Array.Empty<long>();
        return ids.Contains(telegramUserId);
    }

    private static string FormatObject(ConstructionObject obj)
    {
        return
            $"<b>{Escape(obj.Title)}</b>\n" +
            $"Адрес: {Escape(obj.Address)}\n" +
            $"Этап: <b>{Escape(obj.CurrentStage)}</b>\n" +
            $"Статус: {Escape(obj.Status)}";
    }

    private static string FormatReport(DailyReport report)
    {
        return
            $"<b>Отчет по строительству</b>\n" +
            $"Дата: {report.WorkDate:dd.MM.yyyy}\n" +
            $"Этап: <b>{Escape(report.Stage)}</b>\n\n" +
            $"<b>Что сделали:</b>\n{Escape(report.WorkDescription)}\n\n" +
            $"<b>Что дальше:</b>\n{Escape(report.NextPlan)}";
    }

    private static string Escape(string value)
    {
        return value
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;");
    }
}
