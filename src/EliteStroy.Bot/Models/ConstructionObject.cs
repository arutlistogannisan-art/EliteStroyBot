namespace EliteStroy.Bot.Models;

public class ConstructionObject
{
    public int Id { get; set; }
    public long ClientTelegramUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string CurrentStage { get; set; } = "Подготовка к строительству";
    public string Status { get; set; } = "В работе";
    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public List<DailyReport> Reports { get; set; } = new();
}
