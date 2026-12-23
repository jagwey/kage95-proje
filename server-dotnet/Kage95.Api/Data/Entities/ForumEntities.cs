namespace Kage95.Api.Data.Entities;

public class ForumTopic
{
    public uint Id { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public uint UserId { get; set; }
    public uint? MangaId { get; set; }
    public decimal? ChapterNumber { get; set; }
    public bool IsSpoiler { get; set; }
    public bool IsPinned { get; set; }
    public bool IsLocked { get; set; }
    public int ViewCount { get; set; }
    public uint? AcceptedReplyId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LastActivityAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public User User { get; set; } = null!;
    public Manga? Manga { get; set; }
    public ICollection<ForumReply> Replies { get; set; } = [];
    public ICollection<ForumTopicLike> Likes { get; set; } = [];
}

public class ForumReply
{
    public uint Id { get; set; }
    public uint TopicId { get; set; }
    public uint UserId { get; set; }
    public string Body { get; set; } = string.Empty;
    public bool IsSpoiler { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public ForumTopic Topic { get; set; } = null!;
    public User User { get; set; } = null!;
    public ICollection<ForumReplyLike> Likes { get; set; } = [];
}

public class ForumTopicLike
{
    public uint TopicId { get; set; }
    public uint UserId { get; set; }
    public DateTime CreatedAt { get; set; }

    public ForumTopic Topic { get; set; } = null!;
    public User User { get; set; } = null!;
}

public class ForumReplyLike
{
    public uint ReplyId { get; set; }
    public uint UserId { get; set; }
    public DateTime CreatedAt { get; set; }

    public ForumReply Reply { get; set; } = null!;
    public User User { get; set; } = null!;
}
