namespace EliteStroy.Bot.Models;

public class DailyReport
{
    public int Id { get; set; }
    public int ConstructionObjectId { get; set; }
    public ConstructionObject? ConstructionObject { get; set; }

    public DateOnly WorkDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public string Stage { get; set; } = string.Empty;
    public string WorkDescription { get; set; } = string.Empty;
    public string NextPlan { get; set; } = string.Empty;
    public string? PhotoFileId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
