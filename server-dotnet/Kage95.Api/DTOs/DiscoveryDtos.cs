namespace Kage95.Api.DTOs;

public record SiteAnnouncementDto(
    uint Id,
    string Title,
    string Body,
    string Variant,
    bool IsActive,
    DateTime CreatedAt
);

public record CreateAnnouncementRequest(
    string Title,
    string Body,
    string Variant = "info",
    bool IsActive = true
);

public record CollectionOwnerDto(
    uint Id,
    string Username,
    string Role,
    string? AvatarUrl,
    int Level,
    string Title
);

public record CollectionItemDto(
    uint MangaId,
    string MangaTitle,
    string MangaCover,
    decimal Rating,
    uint Chapters,
    string Note,
    DateTime AddedAt
);

public record UserCollectionDto(
    uint Id,
    string Title,
    string Description,
    bool IsPublic,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    CollectionOwnerDto Owner,
    List<CollectionItemDto> Items
);

public record CreateCollectionRequest(
    string Title,
    string Description = "",
    bool IsPublic = true
);

public record UpdateCollectionRequest(
    string Title,
    string Description = "",
    bool IsPublic = true
);

public record AddCollectionItemRequest(
    uint MangaId,
    string Note = ""
);

public record RecommendedMangaDto(
    MangaDto Manga,
    string Reason
);
