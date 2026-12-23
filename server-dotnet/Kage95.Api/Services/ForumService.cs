using Kage95.Api.Data;
using Kage95.Api.Data.Entities;
using Kage95.Api.DTOs;
using Kage95.Api.Middleware;
using Microsoft.EntityFrameworkCore;

namespace Kage95.Api.Services;

/// <summary>
/// KAGE95 Topluluk Forumu iş kuralları: 8 Kanji kategorisi, manga/bölüm bağlantısı,
/// akıllı spoiler açma, sabitleme/kilitleme, beğeni, yanıt bildirimleri ve denetim kaydı.
/// </summary>
public class ForumService(Kage95DbContext db, PointsService points, EngagementService engagement)
{
    public sealed record CategoryMeta(string Key, string Name, string Kanji, string Description, bool StaffOnly = false);

    public static readonly List<CategoryMeta> Categories =
    [
        new("duyuru", "Kage Duyuruları", "告", "Ekipten haberler ve güncellemeler", StaffOnly: true),
        new("dojo", "Dojo", "道", "Genel sohbet, her şey"),
        new("tanisma", "Tanışma", "縁", "Kendini tanıt, yeni yoldaşlar bul"),
        new("seri", "Seri Sohbeti", "巻", "Sevdiğin bir manga hakkında konuş"),
        new("bolum", "Bölüm Tartışması", "話", "Yeni bölümü didik didik et"),
        new("teori", "Teoriler", "謎", "Tahminler, analizler ve derin teoriler"),
        new("oneri", "Öneri", "薦", "Ne okusam? Şunu mutlaka oku!"),
        new("geri", "Site Sesi", "声", "Hata bildirimi, istek ve fikirler"),
    ];

    public async Task<ForumListResponseDto> ListTopicsAsync(
        string? category,
        string? query,
        string? sort,
        uint? mangaId,
        int page,
        User? currentUser)
    {
        page = Math.Max(1, page);
        const int pageSize = 20;

        var counts = await db.ForumTopics.AsNoTracking()
            .GroupBy(t => t.Category)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        var catDtos = Categories.Select(c => new ForumCategoryDto(
            c.Key, c.Name, c.Kanji, c.Description, c.StaffOnly, counts.GetValueOrDefault(c.Key, 0)
        )).ToList();

        var q = db.ForumTopics.AsNoTracking()
            .Include(t => t.User)
            .Include(t => t.Manga)
            .AsQueryable();

        var catKey = (category ?? "").Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(catKey) && catKey != "all")
            q = q.Where(t => t.Category == catKey);

        if (mangaId is > 0)
            q = q.Where(t => t.MangaId == mangaId.Value);

        var search = (query ?? "").Trim();
        if (!string.IsNullOrEmpty(search))
            q = q.Where(t => t.Title.Contains(search) || t.Body.Contains(search));

        var rawTopics = await q.ToListAsync();
        var topicIds = rawTopics.Select(t => t.Id).ToList();

        var replyCounts = await db.ForumReplies.AsNoTracking()
            .Where(r => topicIds.Contains(r.TopicId))
            .GroupBy(r => r.TopicId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        var likeCounts = await db.ForumTopicLikes.AsNoTracking()
            .Where(l => topicIds.Contains(l.TopicId))
            .GroupBy(l => l.TopicId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        var myLikes = currentUser is null
            ? new HashSet<uint>()
            : await db.ForumTopicLikes.AsNoTracking()
                .Where(l => l.UserId == currentUser.Id && topicIds.Contains(l.TopicId))
                .Select(l => l.TopicId)
                .ToHashSetAsync();

        var myProgress = currentUser is null
            ? new Dictionary<uint, uint>()
            : await db.ReadingLists.AsNoTracking()
                .Where(r => r.UserId == currentUser.Id)
                .ToDictionaryAsync(r => r.MangaId, r => r.CurrentChapter);

        IEnumerable<ForumTopic> ordered = (sort ?? "activity").Trim().ToLowerInvariant() switch
        {
            "newest" => rawTopics.OrderByDescending(t => t.IsPinned).ThenByDescending(t => t.CreatedAt),
            "popular" => rawTopics.OrderByDescending(t => t.IsPinned)
                .ThenByDescending(t => likeCounts.GetValueOrDefault(t.Id, 0))
                .ThenByDescending(t => replyCounts.GetValueOrDefault(t.Id, 0)),
            _ => rawTopics.OrderByDescending(t => t.IsPinned).ThenByDescending(t => t.LastActivityAt)
        };

        var slice = ordered.Skip((page - 1) * pageSize).Take(pageSize + 1).ToList();
        var hasMore = slice.Count > pageSize;
        var items = slice.Take(pageSize).ToList();

        var authorTotals = await LoadPointTotalsAsync(items.Select(t => t.UserId).Distinct().ToList());

        var dtos = items.Select(t =>
        {
            var autoUnlock = IsSpoilerAutoUnlocked(t, currentUser, myProgress);
            return new ForumTopicSummaryDto(
                t.Id,
                t.Category,
                t.Title,
                MakeExcerpt(t.Body),
                t.MangaId,
                t.Manga?.Title,
                t.Manga?.Cover,
                t.ChapterNumber,
                t.IsSpoiler,
                autoUnlock,
                t.IsPinned,
                t.IsLocked,
                t.ViewCount,
                t.AcceptedReplyId,
                replyCounts.GetValueOrDefault(t.Id, 0),
                likeCounts.GetValueOrDefault(t.Id, 0),
                myLikes.Contains(t.Id),
                t.CreatedAt,
                t.LastActivityAt,
                t.UpdatedAt,
                BuildAuthor(t.User, authorTotals)
            );
        }).ToList();

        return new ForumListResponseDto(catDtos, dtos, hasMore);
    }

    public async Task<ForumTopicDetailDto> GetTopicDetailAsync(uint id, User? currentUser)
    {
        var topic = await db.ForumTopics
            .Include(t => t.User)
            .Include(t => t.Manga)
            .FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new ApiException(404, "Forum konusu bulunamadı.");

        topic.ViewCount += 1;
        await db.SaveChangesAsync();

        return await BuildTopicDetailAsync(topic, currentUser);
    }

    public async Task<ForumTopicCreatedDto> CreateTopicAsync(User user, CreateForumTopicRequest input)
    {
        var catKey = (input.Category ?? "").Trim().ToLowerInvariant();
        var cat = Categories.FirstOrDefault(c => c.Key == catKey)
            ?? throw new ApiException(400, "Geçersiz forum kategorisi.");

        if (cat.StaffOnly && !UserRoles.IsStaff(user.Role))
            throw new ApiException(403, "Duyuru kategorisinde sadece moderatör veya admin konu açabilir.");

        var title = (input.Title ?? "").Trim();
        var body = (input.Body ?? "").Trim();
        if (title.Length is < 3 or > 120)
            throw new ApiException(400, "Konu başlığı 3–120 karakter olmalı.");
        if (body.Length is < 5 or > 3000)
            throw new ApiException(400, "Konu içeriği 5–3000 karakter olmalı.");

        uint? mangaId = input.MangaId is > 0 ? input.MangaId : null;
        if (mangaId.HasValue && !await db.Mangas.AsNoTracking().AnyAsync(m => m.Id == mangaId.Value))
            throw new ApiException(404, "Bağlanacak manga bulunamadı.");

        decimal? chapterNum = mangaId.HasValue && input.ChapterNumber is > 0 ? input.ChapterNumber : null;
        var isPinned = input.IsPinned && UserRoles.IsStaff(user.Role);
        var now = DateTime.UtcNow;

        var topic = new ForumTopic
        {
            Category = cat.Key,
            Title = title,
            Body = body,
            UserId = user.Id,
            MangaId = mangaId,
            ChapterNumber = chapterNum,
            IsSpoiler = input.IsSpoiler,
            IsPinned = isPinned,
            IsLocked = false,
            CreatedAt = now,
            LastActivityAt = now
        };
        db.ForumTopics.Add(topic);
        await db.SaveChangesAsync();

        var earned = body.Length >= PointsService.MinCommentLength && body.Distinct().Count() >= PointsService.MinCommentDistinctChars
            ? await points.AwardAsync(user.Id, PointsService.ActionComment, $"forumkonu:{topic.Id}")
            : 0;
        await engagement.EvaluateBadgesAsync(user.Id);

        return new ForumTopicCreatedDto(topic.Id, earned);
    }

    public async Task<ForumReplyCreatedDto> CreateReplyAsync(User user, uint topicId, CreateForumReplyRequest input)
    {
        var topic = await db.ForumTopics.FirstOrDefaultAsync(t => t.Id == topicId)
            ?? throw new ApiException(404, "Forum konusu bulunamadı.");

        if (topic.IsLocked && !UserRoles.IsStaff(user.Role))
            throw new ApiException(403, "Bu konu kilitli; yeni yanıt yazılamaz.");

        var body = (input.Body ?? "").Trim();
        if (body.Length is < 1 or > 2000)
            throw new ApiException(400, "Yanıt 1–2000 karakter olmalı.");

        var now = DateTime.UtcNow;
        var reply = new ForumReply
        {
            TopicId = topic.Id,
            UserId = user.Id,
            Body = body,
            IsSpoiler = input.IsSpoiler,
            CreatedAt = now
        };
        db.ForumReplies.Add(reply);
        topic.LastActivityAt = now;
        await db.SaveChangesAsync();

        if (topic.UserId != user.Id)
        {
            await engagement.NotifyAsync(
                topic.UserId,
                "comment_reply",
                $"@{user.Username} forum konuna yanıt verdi",
                $"{topic.Title}: {(body.Length > 90 ? body[..90] + "…" : body)}",
                topic.MangaId
            );
        }

        var earned = body.Length >= PointsService.MinCommentLength && body.Distinct().Count() >= PointsService.MinCommentDistinctChars
            ? await points.AwardAsync(user.Id, PointsService.ActionComment, $"forumyanit:{reply.Id}")
            : 0;
        await engagement.EvaluateBadgesAsync(user.Id);

        var totals = await LoadPointTotalsAsync([user.Id]);
        var dto = new ForumReplyDto(reply.Id, reply.TopicId, reply.Body, reply.IsSpoiler, 0, false, reply.CreatedAt, reply.UpdatedAt, BuildAuthor(user, totals));
        return new ForumReplyCreatedDto(dto, earned);
    }

    public async Task<ForumTopicDetailDto> UpdateTopicAsync(User user, uint topicId, UpdateForumTopicRequest input)
    {
        var topic = await db.ForumTopics
            .Include(t => t.User)
            .Include(t => t.Manga)
            .FirstOrDefaultAsync(t => t.Id == topicId)
            ?? throw new ApiException(404, "Forum konusu bulunamadı.");

        if (topic.UserId != user.Id && !UserRoles.IsStaff(user.Role))
            throw new ApiException(403, "Bu konuyu düzenleme yetkin yok.");

        var title = (input.Title ?? "").Trim();
        var body = (input.Body ?? "").Trim();
        if (title.Length is < 3 or > 120)
            throw new ApiException(400, "Konu başlığı 3–120 karakter olmalı.");
        if (body.Length is < 5 or > 3000)
            throw new ApiException(400, "Konu içeriği 5–3000 karakter olmalı.");

        topic.Title = title;
        topic.Body = body;
        topic.IsSpoiler = input.IsSpoiler;
        topic.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return await BuildTopicDetailAsync(topic, user);
    }

    public async Task<ForumReplyDto> UpdateReplyAsync(User user, uint replyId, UpdateForumReplyRequest input)
    {
        var reply = await db.ForumReplies
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Id == replyId)
            ?? throw new ApiException(404, "Forum yanıtı bulunamadı.");

        if (reply.UserId != user.Id && !UserRoles.IsStaff(user.Role))
            throw new ApiException(403, "Bu yanıtı düzenleme yetkin yok.");

        var body = (input.Body ?? "").Trim();
        if (body.Length is < 1 or > 2000)
            throw new ApiException(400, "Yanıt 1–2000 karakter olmalı.");

        reply.Body = body;
        reply.IsSpoiler = input.IsSpoiler;
        reply.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var likeCount = await db.ForumReplyLikes.AsNoTracking().CountAsync(l => l.ReplyId == replyId);
        var likedByMe = await db.ForumReplyLikes.AsNoTracking().AnyAsync(l => l.ReplyId == replyId && l.UserId == user.Id);
        var totals = await LoadPointTotalsAsync([reply.UserId]);
        return new ForumReplyDto(
            reply.Id, reply.TopicId, reply.Body, reply.IsSpoiler, likeCount, likedByMe,
            reply.CreatedAt, reply.UpdatedAt, BuildAuthor(reply.User, totals)
        );
    }

    public async Task<LikeToggleResultDto> ToggleReplyLikeAsync(User user, uint replyId)
    {
        if (!await db.ForumReplies.AsNoTracking().AnyAsync(r => r.Id == replyId))
            throw new ApiException(404, "Forum yanıtı bulunamadı.");

        var existing = await db.ForumReplyLikes.FirstOrDefaultAsync(l => l.ReplyId == replyId && l.UserId == user.Id);
        bool liked;
        if (existing is null)
        {
            db.ForumReplyLikes.Add(new ForumReplyLike { ReplyId = replyId, UserId = user.Id, CreatedAt = DateTime.UtcNow });
            liked = true;
        }
        else
        {
            db.ForumReplyLikes.Remove(existing);
            liked = false;
        }
        await db.SaveChangesAsync();

        var count = await db.ForumReplyLikes.AsNoTracking().CountAsync(l => l.ReplyId == replyId);
        return new LikeToggleResultDto(liked, count);
    }

    public async Task<ForumAcceptedReplyDto> ToggleAcceptReplyAsync(User user, uint topicId, uint replyId)
    {
        var topic = await db.ForumTopics.FirstOrDefaultAsync(t => t.Id == topicId)
            ?? throw new ApiException(404, "Forum konusu bulunamadı.");

        if (topic.UserId != user.Id && !UserRoles.IsStaff(user.Role))
            throw new ApiException(403, "En iyi yanıtı yalnızca konu sahibi veya moderatör seçebilir.");

        var reply = await db.ForumReplies.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == replyId && r.TopicId == topicId)
            ?? throw new ApiException(404, "Bu konuya ait böyle bir yanıt bulunamadı.");

        var isSelecting = topic.AcceptedReplyId != replyId;
        topic.AcceptedReplyId = isSelecting ? replyId : null;
        await db.SaveChangesAsync();

        if (isSelecting && reply.UserId != user.Id)
        {
            await engagement.NotifyAsync(
                reply.UserId,
                "forum_best_reply",
                "Yanıtın En İyi Yanıt seçildi!",
                $"@{user.Username} \"{topic.Title}\" konusundaki yanıtını En İyi Yanıt olarak işaretledi.",
                topic.MangaId
            );
        }

        return new ForumAcceptedReplyDto(topic.AcceptedReplyId);
    }

    public async Task<LikeToggleResultDto> ToggleTopicLikeAsync(User user, uint topicId)
    {
        if (!await db.ForumTopics.AsNoTracking().AnyAsync(t => t.Id == topicId))
            throw new ApiException(404, "Forum konusu bulunamadı.");

        var existing = await db.ForumTopicLikes.FirstOrDefaultAsync(l => l.TopicId == topicId && l.UserId == user.Id);
        bool liked;
        if (existing is null)
        {
            db.ForumTopicLikes.Add(new ForumTopicLike { TopicId = topicId, UserId = user.Id, CreatedAt = DateTime.UtcNow });
            liked = true;
        }
        else
        {
            db.ForumTopicLikes.Remove(existing);
            liked = false;
        }
        await db.SaveChangesAsync();

        var count = await db.ForumTopicLikes.AsNoTracking().CountAsync(l => l.TopicId == topicId);
        return new LikeToggleResultDto(liked, count);
    }

    public async Task<ForumModerationStateDto> ToggleModerationFlagAsync(User staff, uint topicId, string flag)
    {
        var cleanFlag = (flag ?? "").Trim().ToLowerInvariant();
        if (cleanFlag is not ("pin" or "lock"))
            throw new ApiException(400, "Geçerli alanlar: pin, lock.");

        var topic = await db.ForumTopics.FirstOrDefaultAsync(t => t.Id == topicId)
            ?? throw new ApiException(404, "Forum konusu bulunamadı.");

        if (cleanFlag == "pin") topic.IsPinned = !topic.IsPinned;
        else topic.IsLocked = !topic.IsLocked;

        await db.SaveChangesAsync();
        await engagement.LogAuditAsync(staff, $"forum_{cleanFlag}", $"konu#{topic.Id}",
            $"{topic.Title} -> {(cleanFlag == "pin" ? topic.IsPinned : topic.IsLocked)}");

        return new ForumModerationStateDto(topic.IsPinned, topic.IsLocked);
    }

    public async Task DeleteTopicAsync(User user, uint topicId)
    {
        var topic = await db.ForumTopics.FirstOrDefaultAsync(t => t.Id == topicId)
            ?? throw new ApiException(404, "Forum konusu bulunamadı.");

        var isModAction = topic.UserId != user.Id;
        if (isModAction && !UserRoles.IsStaff(user.Role))
            throw new ApiException(403, "Bu konuyu silme yetkin yok.");

        var title = topic.Title;
        db.ForumTopics.Remove(topic);
        await db.SaveChangesAsync();
        if (isModAction)
            await engagement.LogAuditAsync(user, "forum_delete_topic", $"konu#{topicId}", title);
    }

    public async Task DeleteReplyAsync(User user, uint replyId)
    {
        var reply = await db.ForumReplies.FirstOrDefaultAsync(r => r.Id == replyId)
            ?? throw new ApiException(404, "Forum yanıtı bulunamadı.");

        var isModAction = reply.UserId != user.Id;
        if (isModAction && !UserRoles.IsStaff(user.Role))
            throw new ApiException(403, "Bu yanıtı silme yetkin yok.");

        var topicId = reply.TopicId;
        var topic = await db.ForumTopics.FirstOrDefaultAsync(t => t.Id == topicId);
        if (topic != null && topic.AcceptedReplyId == replyId)
            topic.AcceptedReplyId = null;

        db.ForumReplies.Remove(reply);
        await db.SaveChangesAsync();
        if (isModAction)
            await engagement.LogAuditAsync(user, "forum_delete_reply", $"yanit#{replyId}", $"konu#{topicId}");
    }

    private async Task<ForumTopicDetailDto> BuildTopicDetailAsync(ForumTopic topic, User? currentUser)
    {
        var replies = await db.ForumReplies.AsNoTracking()
            .Include(r => r.User)
            .Where(r => r.TopicId == topic.Id)
            .OrderBy(r => r.Id)
            .ToListAsync();

        var replyIds = replies.Select(r => r.Id).ToList();
        var replyLikeCounts = replyIds.Count == 0
            ? new Dictionary<uint, int>()
            : await db.ForumReplyLikes.AsNoTracking()
                .Where(l => replyIds.Contains(l.ReplyId))
                .GroupBy(l => l.ReplyId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

        var myReplyLikes = currentUser is null || replyIds.Count == 0
            ? new HashSet<uint>()
            : await db.ForumReplyLikes.AsNoTracking()
                .Where(l => l.UserId == currentUser.Id && replyIds.Contains(l.ReplyId))
                .Select(l => l.ReplyId)
                .ToHashSetAsync();

        var likeCount = await db.ForumTopicLikes.AsNoTracking().CountAsync(l => l.TopicId == topic.Id);
        var likedByMe = currentUser != null && await db.ForumTopicLikes.AsNoTracking()
            .AnyAsync(l => l.TopicId == topic.Id && l.UserId == currentUser.Id);

        var myProgress = currentUser is null || !topic.MangaId.HasValue
            ? new Dictionary<uint, uint>()
            : await db.ReadingLists.AsNoTracking()
                .Where(r => r.UserId == currentUser.Id && r.MangaId == topic.MangaId.Value)
                .ToDictionaryAsync(r => r.MangaId, r => r.CurrentChapter);

        var userIds = replies.Select(r => r.UserId).Append(topic.UserId).Distinct().ToList();
        var totals = await LoadPointTotalsAsync(userIds);

        var replyDtos = replies.Select(r => new ForumReplyDto(
            r.Id,
            r.TopicId,
            r.Body,
            r.IsSpoiler,
            replyLikeCounts.GetValueOrDefault(r.Id, 0),
            myReplyLikes.Contains(r.Id),
            r.CreatedAt,
            r.UpdatedAt,
            BuildAuthor(r.User, totals)
        )).ToList();

        return new ForumTopicDetailDto(
            topic.Id,
            topic.Category,
            topic.Title,
            topic.Body,
            topic.MangaId,
            topic.Manga?.Title,
            topic.Manga?.Cover,
            topic.ChapterNumber,
            topic.IsSpoiler,
            IsSpoilerAutoUnlocked(topic, currentUser, myProgress),
            topic.IsPinned,
            topic.IsLocked,
            topic.ViewCount,
            topic.AcceptedReplyId,
            replyDtos.Count,
            likeCount,
            likedByMe,
            topic.CreatedAt,
            topic.LastActivityAt,
            topic.UpdatedAt,
            BuildAuthor(topic.User, totals),
            replyDtos
        );
    }

    private async Task<Dictionary<uint, int>> LoadPointTotalsAsync(List<uint> userIds)
    {
        if (userIds.Count == 0) return [];
        return await db.PointRecords.AsNoTracking()
            .Where(p => p.Points != 0 && userIds.Contains(p.UserId))
            .GroupBy(p => p.UserId)
            .Select(g => new { g.Key, Total = g.Sum(x => x.Points) })
            .ToDictionaryAsync(x => x.Key, x => x.Total);
    }

    private static ForumAuthorDto BuildAuthor(User u, Dictionary<uint, int> totals)
    {
        var total = totals.GetValueOrDefault(u.Id, 0);
        return new ForumAuthorDto(u.Id, u.Username, u.Role, u.AvatarUrl, PointsService.ComputeLevel(total), PointsService.ComputeTitle(total));
    }

    private static bool IsSpoilerAutoUnlocked(ForumTopic topic, User? user, Dictionary<uint, uint> myProgress)
    {
        if (!topic.IsSpoiler) return true;
        if (user is null) return false;
        if (topic.UserId == user.Id || UserRoles.IsStaff(user.Role)) return true;
        if (topic.MangaId.HasValue && topic.ChapterNumber.HasValue
            && myProgress.TryGetValue(topic.MangaId.Value, out var currentChapter))
        {
            return currentChapter >= topic.ChapterNumber.Value;
        }
        return false;
    }

    private static string MakeExcerpt(string body)
    {
        var flat = body.Replace("\r", " ").Replace("\n", " ").Trim();
        return flat.Length <= 150 ? flat : flat[..150] + "…";
    }
}
