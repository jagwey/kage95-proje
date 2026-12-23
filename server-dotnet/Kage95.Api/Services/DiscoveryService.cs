using Kage95.Api.Data;
using Kage95.Api.Data.Entities;
using Kage95.Api.DTOs;
using Kage95.Api.Middleware;
using Microsoft.EntityFrameworkCore;

namespace Kage95.Api.Services;

/// <summary>
/// Site duyuru bandı, kullanıcı özel koleksiyonları ve kişiselleştirilmiş manga önerileri.
/// </summary>
public class DiscoveryService(Kage95DbContext db, EngagementService engagement)
{
    private static readonly HashSet<string> AllowedAnnouncementVariants = ["info", "warning", "promo"];

    public async Task<List<SiteAnnouncementDto>> GetActiveAnnouncementsAsync()
    {
        return await db.SiteAnnouncements.AsNoTracking()
            .Where(a => a.IsActive)
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.Id)
            .Select(a => new SiteAnnouncementDto(a.Id, a.Title, a.Body, a.Variant, a.IsActive, a.CreatedAt))
            .ToListAsync();
    }

    public async Task<List<SiteAnnouncementDto>> ListAllAnnouncementsAsync()
    {
        return await db.SiteAnnouncements.AsNoTracking()
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.Id)
            .Select(a => new SiteAnnouncementDto(a.Id, a.Title, a.Body, a.Variant, a.IsActive, a.CreatedAt))
            .ToListAsync();
    }

    public async Task<SiteAnnouncementDto> CreateAnnouncementAsync(User staff, CreateAnnouncementRequest input)
    {
        var title = (input.Title ?? "").Trim();
        var body = (input.Body ?? "").Trim();
        var variant = (input.Variant ?? "info").Trim().ToLowerInvariant();
        if (title.Length is < 3 or > 120)
            throw new ApiException(400, "Duyuru başlığı 3–120 karakter olmalı.");
        if (body.Length is < 5 or > 400)
            throw new ApiException(400, "Duyuru metni 5–400 karakter olmalı.");
        if (!AllowedAnnouncementVariants.Contains(variant))
            throw new ApiException(400, "Geçerli türler: info, warning, promo.");

        var entity = new SiteAnnouncement
        {
            Title = title,
            Body = body,
            Variant = variant,
            IsActive = input.IsActive,
            CreatedByUserId = staff.Id,
            CreatedAt = DateTime.UtcNow
        };
        db.SiteAnnouncements.Add(entity);
        await db.SaveChangesAsync();

        await engagement.LogAuditAsync(staff, "announcement_create", $"duyuru#{entity.Id}", $"{entity.Title} ({entity.Variant})");
        return new SiteAnnouncementDto(entity.Id, entity.Title, entity.Body, entity.Variant, entity.IsActive, entity.CreatedAt);
    }

    public async Task<SiteAnnouncementDto> ToggleAnnouncementAsync(User staff, uint id)
    {
        var entity = await db.SiteAnnouncements.FirstOrDefaultAsync(a => a.Id == id)
            ?? throw new ApiException(404, "Site duyurusu bulunamadı.");

        entity.IsActive = !entity.IsActive;
        await db.SaveChangesAsync();

        await engagement.LogAuditAsync(staff, "announcement_toggle", $"duyuru#{entity.Id}", $"isActive={entity.IsActive}");
        return new SiteAnnouncementDto(entity.Id, entity.Title, entity.Body, entity.Variant, entity.IsActive, entity.CreatedAt);
    }

    public async Task DeleteAnnouncementAsync(User staff, uint id)
    {
        var entity = await db.SiteAnnouncements.FirstOrDefaultAsync(a => a.Id == id)
            ?? throw new ApiException(404, "Site duyurusu bulunamadı.");

        var title = entity.Title;
        db.SiteAnnouncements.Remove(entity);
        await db.SaveChangesAsync();

        await engagement.LogAuditAsync(staff, "announcement_delete", $"duyuru#{id}", title);
    }

    public async Task<List<UserCollectionDto>> ListCollectionsAsync(User? currentUser, bool mineOnly)
    {
        if (mineOnly && currentUser is null)
            throw new ApiException(401, "Kendi koleksiyonlarını görmek için giriş yapmalısın.");

        var query = db.UserCollections.AsNoTracking()
            .Include(c => c.User)
            .Include(c => c.Items)
                .ThenInclude(i => i.Manga)
            .AsQueryable();

        if (mineOnly)
            query = query.Where(c => c.UserId == currentUser!.Id);
        else
            query = query.Where(c => c.IsPublic || (currentUser != null && c.UserId == currentUser.Id));

        var collections = await query
            .OrderByDescending(c => c.UpdatedAt)
            .ThenByDescending(c => c.Id)
            .Take(60)
            .ToListAsync();

        var ownerIds = collections.Select(c => c.UserId).Distinct().ToList();
        var totals = ownerIds.Count == 0
            ? new Dictionary<uint, int>()
            : await db.PointRecords.AsNoTracking()
                .Where(p => p.Points != 0 && ownerIds.Contains(p.UserId))
                .GroupBy(p => p.UserId)
                .Select(g => new { g.Key, Total = g.Sum(x => x.Points) })
                .ToDictionaryAsync(x => x.Key, x => x.Total);

        var ratingStats = await db.Ratings.AsNoTracking()
            .GroupBy(r => r.MangaId)
            .Select(g => new { MangaId = g.Key, Avg = g.Average(x => (double)x.Score) })
            .ToDictionaryAsync(x => x.MangaId, x => (decimal)x.Avg);

        return collections.Select(c => BuildCollectionDto(c, totals, ratingStats)).ToList();
    }

    public async Task<UserCollectionDto> CreateCollectionAsync(User user, CreateCollectionRequest input)
    {
        var title = (input.Title ?? "").Trim();
        var desc = (input.Description ?? "").Trim();
        if (title.Length is < 2 or > 80)
            throw new ApiException(400, "Koleksiyon adı 2–80 karakter olmalı.");
        if (desc.Length > 320)
            throw new ApiException(400, "Koleksiyon açıklaması en fazla 320 karakter olabilir.");

        var existingCount = await db.UserCollections.CountAsync(c => c.UserId == user.Id);
        if (existingCount >= 25)
            throw new ApiException(400, "En fazla 25 koleksiyon oluşturabilirsin.");

        var now = DateTime.UtcNow;
        var col = new UserCollection
        {
            UserId = user.Id,
            Title = title,
            Description = desc,
            IsPublic = input.IsPublic,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.UserCollections.Add(col);
        await db.SaveChangesAsync();

        return await LoadSingleCollectionDtoAsync(col.Id);
    }

    public async Task<UserCollectionDto> UpdateCollectionAsync(User user, uint id, UpdateCollectionRequest input)
    {
        var col = await db.UserCollections.FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new ApiException(404, "Koleksiyon bulunamadı.");
        if (col.UserId != user.Id && !UserRoles.IsStaff(user.Role))
            throw new ApiException(403, "Bu koleksiyonu düzenleme yetkin yok.");

        var title = (input.Title ?? "").Trim();
        var desc = (input.Description ?? "").Trim();
        if (title.Length is < 2 or > 80)
            throw new ApiException(400, "Koleksiyon adı 2–80 karakter olmalı.");
        if (desc.Length > 320)
            throw new ApiException(400, "Koleksiyon açıklaması en fazla 320 karakter olabilir.");

        col.Title = title;
        col.Description = desc;
        col.IsPublic = input.IsPublic;
        col.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return await LoadSingleCollectionDtoAsync(col.Id);
    }

    public async Task DeleteCollectionAsync(User user, uint id)
    {
        var col = await db.UserCollections.FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new ApiException(404, "Koleksiyon bulunamadı.");
        if (col.UserId != user.Id && !UserRoles.IsStaff(user.Role))
            throw new ApiException(403, "Bu koleksiyonu silme yetkin yok.");

        db.UserCollections.Remove(col);
        await db.SaveChangesAsync();
    }

    public async Task<UserCollectionDto> AddCollectionItemAsync(User user, uint collectionId, AddCollectionItemRequest input)
    {
        var col = await db.UserCollections.FirstOrDefaultAsync(c => c.Id == collectionId)
            ?? throw new ApiException(404, "Koleksiyon bulunamadı.");
        if (col.UserId != user.Id)
            throw new ApiException(403, "Yalnızca kendi koleksiyonuna manga ekleyebilirsin.");

        if (!await db.Mangas.AsNoTracking().AnyAsync(m => m.Id == input.MangaId))
            throw new ApiException(404, "Manga bulunamadı.");

        var note = (input.Note ?? "").Trim();
        if (note.Length > 160)
            throw new ApiException(400, "Koleksiyon notu en fazla 160 karakter olabilir.");

        var existing = await db.UserCollectionItems
            .FirstOrDefaultAsync(i => i.CollectionId == collectionId && i.MangaId == input.MangaId);
        var now = DateTime.UtcNow;
        if (existing is null)
        {
            var nextOrder = await db.UserCollectionItems.CountAsync(i => i.CollectionId == collectionId);
            db.UserCollectionItems.Add(new UserCollectionItem
            {
                CollectionId = collectionId,
                MangaId = input.MangaId,
                Note = note,
                SortOrder = nextOrder,
                AddedAt = now
            });
        }
        else
        {
            existing.Note = note;
        }
        col.UpdatedAt = now;
        await db.SaveChangesAsync();

        return await LoadSingleCollectionDtoAsync(col.Id);
    }

    public async Task<UserCollectionDto> RemoveCollectionItemAsync(User user, uint collectionId, uint mangaId)
    {
        var col = await db.UserCollections.FirstOrDefaultAsync(c => c.Id == collectionId)
            ?? throw new ApiException(404, "Koleksiyon bulunamadı.");
        if (col.UserId != user.Id && !UserRoles.IsStaff(user.Role))
            throw new ApiException(403, "Bu koleksiyondan manga çıkarma yetkin yok.");

        var item = await db.UserCollectionItems
            .FirstOrDefaultAsync(i => i.CollectionId == collectionId && i.MangaId == mangaId)
            ?? throw new ApiException(404, "Bu manga koleksiyonda yok.");

        db.UserCollectionItems.Remove(item);
        col.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return await LoadSingleCollectionDtoAsync(col.Id);
    }

    public async Task<List<RecommendedMangaDto>> GetRecommendationsAsync(User? currentUser, int limit = 6)
    {
        limit = Math.Clamp(limit, 1, 12);
        var mangas = await db.Mangas.AsNoTracking().OrderBy(m => m.Id).ToListAsync();
        if (mangas.Count == 0) return [];

        var ratingStats = await db.Ratings.AsNoTracking()
            .GroupBy(r => r.MangaId)
            .Select(g => new { MangaId = g.Key, Avg = g.Average(x => (double)x.Score), Count = g.Count() })
            .ToDictionaryAsync(x => x.MangaId);
        var chapterCounts = await db.Chapters.AsNoTracking()
            .GroupBy(c => c.MangaId)
            .Select(g => new { MangaId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.MangaId, x => x.Count);

        MangaDto ToDto(Manga m)
        {
            var hasRatings = ratingStats.TryGetValue(m.Id, out var stat);
            var rating = hasRatings ? Math.Round((decimal)stat!.Avg, 1, MidpointRounding.AwayFromZero) : m.CatalogRating;
            var ratingCount = hasRatings ? stat!.Count : 0;
            return new MangaDto(
                m.Id, m.Title, m.JapaneseTitle, m.Author, m.Genres, m.Summary, m.Cover, m.Status,
                rating, ratingCount, m.Chapters, chapterCounts.GetValueOrDefault(m.Id, 0),
                m.Year, m.Views, m.Accent
            );
        }

        if (currentUser is null)
        {
            return mangas
                .Select(ToDto)
                .OrderByDescending(m => m.Rating)
                .ThenByDescending(m => m.UploadedChapters)
                .Take(limit)
                .Select(m => new RecommendedMangaDto(m, "Topluluğun en yüksek puanlı serilerinden"))
                .ToList();
        }

        var favIds = await db.Favorites.AsNoTracking()
            .Where(f => f.UserId == currentUser.Id)
            .Select(f => f.MangaId)
            .ToHashSetAsync();

        var highRatedIds = await db.Ratings.AsNoTracking()
            .Where(r => r.UserId == currentUser.Id && r.Score >= 7)
            .Select(r => r.MangaId)
            .ToHashSetAsync();

        var listIds = await db.ReadingLists.AsNoTracking()
            .Where(r => r.UserId == currentUser.Id)
            .Select(r => r.MangaId)
            .ToHashSetAsync();

        var likedSeedIds = favIds.Concat(highRatedIds).Concat(listIds).ToHashSet();
        var genreAffinity = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var seed in mangas.Where(m => likedSeedIds.Contains(m.Id)))
        {
            var weight = (favIds.Contains(seed.Id) ? 3 : 0)
                       + (highRatedIds.Contains(seed.Id) ? 2 : 0)
                       + (listIds.Contains(seed.Id) ? 1 : 0);
            foreach (var g in seed.Genres)
                genreAffinity[g] = genreAffinity.GetValueOrDefault(g, 0) + weight;
        }

        var excludedIds = favIds.Concat(listIds).ToHashSet();
        var candidates = mangas.Where(m => !excludedIds.Contains(m.Id)).ToList();
        if (candidates.Count == 0)
            candidates = mangas;

        var scored = candidates.Select(m =>
        {
            var dto = ToDto(m);
            var matchedGenres = m.Genres
                .Where(g => genreAffinity.ContainsKey(g))
                .OrderByDescending(g => genreAffinity[g])
                .ToList();
            var genreScore = matchedGenres.Sum(g => genreAffinity[g]);
            var reason = matchedGenres.Count > 0
                ? $"Sevdiğin türlerle eşleşiyor: {string.Join(", ", matchedGenres.Take(2))}"
                : "Kataloğun öne çıkan serilerinden";
            return new
            {
                Dto = dto,
                Reason = reason,
                Score = genreScore * 10.0 + (double)dto.Rating
            };
        })
        .OrderByDescending(x => x.Score)
        .ThenByDescending(x => x.Dto.UploadedChapters)
        .Take(limit)
        .Select(x => new RecommendedMangaDto(x.Dto, x.Reason))
        .ToList();

        return scored;
    }

    private async Task<UserCollectionDto> LoadSingleCollectionDtoAsync(uint id)
    {
        var col = await db.UserCollections.AsNoTracking()
            .Include(c => c.User)
            .Include(c => c.Items)
                .ThenInclude(i => i.Manga)
            .FirstAsync(c => c.Id == id);

        var total = await db.PointRecords.AsNoTracking()
            .Where(p => p.Points != 0 && p.UserId == col.UserId)
            .SumAsync(p => (int?)p.Points) ?? 0;

        var mangaIds = col.Items.Select(i => i.MangaId).Distinct().ToList();
        var ratingStats = mangaIds.Count == 0
            ? new Dictionary<uint, decimal>()
            : await db.Ratings.AsNoTracking()
                .Where(r => mangaIds.Contains(r.MangaId))
                .GroupBy(r => r.MangaId)
                .Select(g => new { MangaId = g.Key, Avg = g.Average(x => (double)x.Score) })
                .ToDictionaryAsync(x => x.MangaId, x => (decimal)x.Avg);

        return BuildCollectionDto(col, new Dictionary<uint, int> { [col.UserId] = total }, ratingStats);
    }

    private static UserCollectionDto BuildCollectionDto(
        UserCollection col,
        Dictionary<uint, int> totals,
        Dictionary<uint, decimal> ratingStats)
    {
        var total = totals.GetValueOrDefault(col.UserId, 0);
        var owner = new CollectionOwnerDto(
            col.User.Id,
            col.User.Username,
            col.User.Role,
            col.User.AvatarUrl,
            PointsService.ComputeLevel(total),
            PointsService.ComputeTitle(total)
        );
        var items = col.Items
            .OrderBy(i => i.SortOrder)
            .ThenBy(i => i.AddedAt)
            .Select(i =>
            {
                var rating = ratingStats.TryGetValue(i.MangaId, out var avg)
                    ? Math.Round(avg, 1, MidpointRounding.AwayFromZero)
                    : i.Manga.CatalogRating;
                return new CollectionItemDto(
                    i.MangaId,
                    i.Manga.Title,
                    i.Manga.Cover,
                    rating,
                    i.Manga.Chapters,
                    i.Note,
                    i.AddedAt
                );
            })
            .ToList();

        return new UserCollectionDto(
            col.Id,
            col.Title,
            col.Description,
            col.IsPublic,
            col.CreatedAt,
            col.UpdatedAt,
            owner,
            items
        );
    }
}
