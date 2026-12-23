namespace Kage95.Api.Data.Entities;

public static class UserRoles
{
    public const string User = "user";
    public const string Author = "author";
    public const string Moderator = "moderator";
    public const string Admin = "admin";

    public static readonly string[] All = [User, Author, Moderator, Admin];

    public static bool IsStaff(string? role) => role is Admin or Moderator;
    public static bool CanManageCatalog(string? role) => role is Admin or Moderator or Author;
}

public static class ApplicationStatuses
{
    public const string Pending = "pending";
    public const string Approved = "approved";
    public const string Rejected = "rejected";
}

public static class ApplicationTypes
{
    public const string Author = "author";
    public const string Moderator = "moderator";

    public static readonly string[] All = [Author, Moderator];
}

public class RoleApplication
{
    public uint Id { get; set; }
    public uint UserId { get; set; }
    public string RequestedRole { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? PortfolioUrl { get; set; }
    public string Status { get; set; } = ApplicationStatuses.Pending;
    public uint? ReviewedByUserId { get; set; }
    public string? ReviewNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }

    public User User { get; set; } = null!;
    public User? ReviewedByUser { get; set; }
}

public class User
{
    public uint Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = UserRoles.User;
    public string? Bio { get; set; }
    public string? AvatarUrl { get; set; }
    public DateTime? BannedUntil { get; set; }
    public string? BanReason { get; set; }
    public DateTime? MutedUntil { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<Session> Sessions { get; set; } = [];
    public ICollection<Favorite> Favorites { get; set; } = [];
    public ICollection<Rating> Ratings { get; set; } = [];
    public ICollection<Comment> Comments { get; set; } = [];
    public ICollection<ReadingListEntry> ReadingList { get; set; } = [];
    public ICollection<PointRecord> PointRecords { get; set; } = [];
    public ICollection<Notification> Notifications { get; set; } = [];
    public ICollection<UserBadge> Badges { get; set; } = [];
}

public class Session
{
    public byte[] TokenHash { get; set; } = [];
    public uint UserId { get; set; }
    public DateTime ExpiresAt { get; set; }

    public User User { get; set; } = null!;
}
