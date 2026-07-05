namespace EliteStroy.Bot.Bot;

public static class Keyboards
{
    public static object ClientMenu() => new
    {
        keyboard = new[]
        {
            new[] { new { text = "🏠 Мой объект" }, new { text = "📍 Текущий этап" } },
            new[] { new { text = "📋 Отчет за сегодня" }, new { text = "🖼 Последний фотоотчет" } },
            new[] { new { text = "💬 Связаться с менеджером" } }
        },
        resize_keyboard = true
    };

    public static object AdminMenu() => new
    {
        keyboard = new[]
        {
            new[] { new { text = "📊 Объекты" }, new { text = "🛠 Инструкция админа" } },
            new[] { new { text = "🏠 Мой объект" }, new { text = "📋 Отчет за сегодня" } }
        },
        resize_keyboard = true
    };
}
