namespace Kage95.Api.DTOs;

public record ForumCategoryDto(
    string Key,
    string Name,
    string Kanji,
    string Description,
    bool StaffOnly,
    int TopicCount
);

public record ForumAuthorDto(
    uint Id,
    string Username,
    string Role,
    string? AvatarUrl,
    int Level,
    string Title
);

public record ForumTopicSummaryDto(
    uint Id,
    string Category,
    string Title,
    string Excerpt,
    uint? MangaId,
    string? MangaTitle,
    string? MangaCover,
    decimal? ChapterNumber,
    bool IsSpoiler,
    bool SpoilerAutoUnlocked,
    bool IsPinned,
    bool IsLocked,
    int ViewCount,
    uint? AcceptedReplyId,
    int ReplyCount,
    int LikeCount,
    bool LikedByMe,
    DateTime CreatedAt,
    DateTime LastActivityAt,
    DateTime? UpdatedAt,
    ForumAuthorDto Author
);

public record ForumReplyDto(
    uint Id,
    uint TopicId,
    string Body,
    bool IsSpoiler,
    int LikeCount,
    bool LikedByMe,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    ForumAuthorDto Author
);

public record ForumTopicDetailDto(
    uint Id,
    string Category,
    string Title,
    string Body,
    uint? MangaId,
    string? MangaTitle,
    string? MangaCover,
    decimal? ChapterNumber,
    bool IsSpoiler,
    bool SpoilerAutoUnlocked,
    bool IsPinned,
    bool IsLocked,
    int ViewCount,
    uint? AcceptedReplyId,
    int ReplyCount,
    int LikeCount,
    bool LikedByMe,
    DateTime CreatedAt,
    DateTime LastActivityAt,
    DateTime? UpdatedAt,
    ForumAuthorDto Author,
    List<ForumReplyDto> Replies
);

public record ForumListResponseDto(
    List<ForumCategoryDto> Categories,
    List<ForumTopicSummaryDto> Topics,
    bool HasMore
);

public record CreateForumTopicRequest(
    string Category,
    string Title,
    string Body,
    uint? MangaId = null,
    decimal? ChapterNumber = null,
    bool IsSpoiler = false,
    bool IsPinned = false
);

public record CreateForumReplyRequest(
    string Body,
    bool IsSpoiler = false
);

public record UpdateForumTopicRequest(
    string Title,
    string Body,
    bool IsSpoiler = false
);

public record UpdateForumReplyRequest(
    string Body,
    bool IsSpoiler = false
);

public record ForumTopicCreatedDto(uint Id, int PointsEarned = 0);
public record ForumReplyCreatedDto(ForumReplyDto Reply, int PointsEarned = 0);
public record ForumModerationStateDto(bool IsPinned, bool IsLocked);
public record ForumAcceptedReplyDto(uint? AcceptedReplyId);
