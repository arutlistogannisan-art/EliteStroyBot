namespace EliteStroy.Bot.Models;

public class UserProfile
{
    public int Id { get; set; }
    public long TelegramUserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = UserRole.Client;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public List<ConstructionObject> Objects { get; set; } = new();
}
