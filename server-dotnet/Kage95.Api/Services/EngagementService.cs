using Kage95.Api.Data;
using Kage95.Api.Data.Entities;
using Kage95.Api.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Kage95.Api.Services;

/// <summary>Bildirimler, otomatik rozet/başarım sistemi ve admin denetim kaydı servisi.</summary>
public class EngagementService(Kage95DbContext db, PointsService points)
{
    public sealed record BadgeDefinition(string Code, string Name, string Description, string Icon);

    public static readonly List<BadgeDefinition> BadgeCatalog =
    [
        new("first_comment", "İlk Söz", "İlk yorumunu yazdın.", "💬"),
        new("critic", "Eleştirmen", "En az 3 farklı mangayı puanladın.", "⭐"),
        new("reader_1", "İlk Sayfa", "İlk manga bölümünü tamamladın.", "📖"),
        new("collector", "Koleksiyoncu", "Kütüphanene en az 3 manga ekledin.", "❤️"),
        new("social_1", "Gölge Dostu", "İlk arkadaşını edindin.", "🤝"),
        new("avatar_set", "Yüzünü Göster", "Profil fotoğrafını ayarladın.", "🖼️"),
        new("rank_genc_golge", "Genç Gölge", "Seviye 3 (Genç Gölge) rütbesine ulaştın.", "🌙"),
        new("rank_golge", "Gölge", "Seviye 6 (Gölge) rütbesine ulaştın.", "⚔️"),
        new("rank_usta", "Usta", "Seviye 12 (Usta) rütbesine ulaştın.", "🔥"),
        new("rank_efsane", "Efsane", "Seviye 25 (Efsane) rütbesine ulaştın.", "👑"),
    ];

    public async Task NotifyAsync(uint userId, string type, string title, string body, uint? linkMangaId = null)
    {
        try
        {
            db.Notifications.Add(new Notification
            {
                UserId = userId,
                Type = type,
                Title = title.Length > 120 ? title[..120] : title,
                Body = body.Length > 300 ? body[..300] : body,
                LinkMangaId = linkMangaId,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }
        catch { }
    }

    public async Task LogAuditAsync(User actor, string action, string target, string? details = null)
    {
        try
        {
            db.AuditLogs.Add(new AuditLog
            {
                ActorId = actor.Id,
                ActorUsername = actor.Username,
                Action = action,
                Target = target.Length > 120 ? target[..120] : target,
                Details = details is { Length: > 300 } ? details[..300] : details,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }
        catch { }
    }

    public async Task EvaluateBadgesAsync(uint userId)
    {
        try
        {
            var existing = await db.UserBadges.AsNoTracking()
                .Where(b => b.UserId == userId)
                .Select(b => b.BadgeCode)
                .ToHashSetAsync();

            var toUnlock = new List<string>();
            void Check(string code, bool condition)
            {
                if (condition && !existing.Contains(code)) toUnlock.Add(code);
            }

            if (!existing.Contains("first_comment"))
                Check("first_comment", await db.Comments.AsNoTracking().AnyAsync(c => c.UserId == userId));

            if (!existing.Contains("critic"))
                Check("critic", await db.Ratings.AsNoTracking().CountAsync(r => r.UserId == userId) >= 3);

            if (!existing.Contains("reader_1"))
                Check("reader_1", await db.PointRecords.AsNoTracking()
                    .AnyAsync(p => p.UserId == userId && p.Action == PointsService.ActionChapterRead));

            if (!existing.Contains("collector"))
            {
                var favIds = await db.Favorites.AsNoTracking().Where(f => f.UserId == userId).Select(f => f.MangaId).ToListAsync();
                var rlIds = await db.ReadingLists.AsNoTracking().Where(r => r.UserId == userId).Select(r => r.MangaId).ToListAsync();
                Check("collector", favIds.Union(rlIds).Count() >= 3);
            }

            if (!existing.Contains("social_1"))
                Check("social_1", await db.Friendships.AsNoTracking().AnyAsync(f =>
                    f.Status == FriendshipStatuses.Accepted && (f.UserLow == userId || f.UserHigh == userId)));

            if (!existing.Contains("avatar_set"))
            {
                var avatar = await db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.AvatarUrl).FirstOrDefaultAsync();
                Check("avatar_set", !string.IsNullOrWhiteSpace(avatar));
            }

            var total = await points.GetTotalPointsAsync(userId);
            var level = PointsService.ComputeLevel(total);
            Check("rank_genc_golge", level >= 3);
            Check("rank_golge", level >= 6);
            Check("rank_usta", level >= 12);
            Check("rank_efsane", level >= 25);

            if (toUnlock.Count == 0) return;

            var now = DateTime.UtcNow;
            foreach (var code in toUnlock)
            {
                db.UserBadges.Add(new UserBadge { UserId = userId, BadgeCode = code, UnlockedAt = now });
                var def = BadgeCatalog.FirstOrDefault(b => b.Code == code);
                if (def != null)
                {
                    db.Notifications.Add(new Notification
                    {
                        UserId = userId,
                        Type = "badge",
                        Title = $"Yeni Rozet: {def.Icon} {def.Name}",
                        Body = def.Description,
                        IsRead = false,
                        CreatedAt = now
                    });
                }
            }
            await db.SaveChangesAsync();
        }
        catch { }
    }

    public async Task<List<BadgeDto>> GetUserBadgesAsync(uint userId)
    {
        await EvaluateBadgesAsync(userId);
        var unlocked = await db.UserBadges.AsNoTracking()
            .Where(b => b.UserId == userId)
            .ToDictionaryAsync(b => b.BadgeCode, b => b.UnlockedAt);

        return BadgeCatalog.Select(def => new BadgeDto(
            def.Code,
            def.Name,
            def.Description,
            def.Icon,
            unlocked.ContainsKey(def.Code),
            unlocked.TryGetValue(def.Code, out var dt) ? dt : null
        )).ToList();
    }
}
