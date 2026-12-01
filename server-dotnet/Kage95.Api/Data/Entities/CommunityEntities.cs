namespace Kage95.Api.Data.Entities;

public class Notification
{
    public uint Id { get; set; }
    public uint UserId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public uint? LinkMangaId { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }

    public User User { get; set; } = null!;
}

public class UserBadge
{
    public uint UserId { get; set; }
    public string BadgeCode { get; set; } = string.Empty;
    public DateTime UnlockedAt { get; set; }

    public User User { get; set; } = null!;
}

public class AuditLog
{
    public uint Id { get; set; }
    public uint? ActorId { get; set; }
    public string ActorUsername { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Target { get; set; } = string.Empty;
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; }

    public User? Actor { get; set; }
}
