namespace Kage95.Api.Data.Entities;

public class SiteAnnouncement
{
    public uint Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Variant { get; set; } = "info";
    public bool IsActive { get; set; } = true;
    public uint CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }

    public User CreatedBy { get; set; } = null!;
}

public class UserCollection
{
    public uint Id { get; set; }
    public uint UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsPublic { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public User User { get; set; } = null!;
    public ICollection<UserCollectionItem> Items { get; set; } = [];
}

public class UserCollectionItem
{
    public uint CollectionId { get; set; }
    public uint MangaId { get; set; }
    public string Note { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public DateTime AddedAt { get; set; }

    public UserCollection Collection { get; set; } = null!;
    public Manga Manga { get; set; } = null!;
}
