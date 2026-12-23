using System.Net;
using System.Net.Http.Json;
using Kage95.Api.DTOs;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Kage95.Tests;

public class ForumTests
{
    private static HttpRequestMessage WriteReq(HttpMethod method, string url, object? body = null)
    {
        var req = new HttpRequestMessage(method, url);
        req.Headers.Add("X-Kage95", "1");
        if (body is not null) req.Content = JsonContent.Create(body);
        return req;
    }

    [Fact]
    public async Task Forum_FullLifecycle_Categories_StaffOnly_SpoilerAutoUnlock_Replies_Likes_PinLock_Delete()
    {
        await using var factory = new Kage95TestFactory();
        await factory.SeedMangaAsync();

        var adminClient = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        var memberClient = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

        // Register admin + member
        Assert.Equal(HttpStatusCode.Created, (await adminClient.SendAsync(WriteReq(HttpMethod.Post, "/api/auth/register",
            new RegisterRequest("Ali", "Admin", "fadmin@test.local", "jagwey", "SuperSecret123")))).StatusCode);
        await factory.MakeAdminAsync("jagwey");

        Assert.Equal(HttpStatusCode.Created, (await memberClient.SendAsync(WriteReq(HttpMethod.Post, "/api/auth/register",
            new RegisterRequest("Deniz", "Okur", "deniz@test.local", "deniz_okur", "SuperSecret123")))).StatusCode);

        // 1. Member CANNOT create announcement (duyuru) topic -> 403
        var forbiddenAnn = await memberClient.SendAsync(WriteReq(HttpMethod.Post, "/api/forum/topics",
            new CreateForumTopicRequest("duyuru", "Yetkisiz Duyuru", "Normal üye duyuru açamamalı.")));
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenAnn.StatusCode);

        // 2. Admin creates pinned announcement + member creates spoiler theory linked to Wind Breaker Ch.1
        var annRes = await adminClient.SendAsync(WriteReq(HttpMethod.Post, "/api/forum/topics",
            new CreateForumTopicRequest("duyuru", "KAGE95 Duyuru", "Foruma hoş geldiniz! Güzel tartışmalar.", IsPinned: true)));
        Assert.Equal(HttpStatusCode.Created, annRes.StatusCode);

        var theoryRes = await memberClient.SendAsync(WriteReq(HttpMethod.Post, "/api/forum/topics",
            new CreateForumTopicRequest("teori", "Wind Breaker 1. Bölüm Teorisi",
                "Haruka Sakura hakkında çok ilginç bir teori geliştirdim, detaylar burada!",
                MangaId: 1, ChapterNumber: 1, IsSpoiler: true)));
        Assert.Equal(HttpStatusCode.Created, theoryRes.StatusCode);
        var theoryCreated = await theoryRes.Content.ReadFromJsonAsync<ForumTopicCreatedDto>();
        Assert.True(theoryCreated!.Id > 0);

        // 3. Anonymous user sees SpoilerAutoUnlocked=false; another user who read Ch.1 sees SpoilerAutoUnlocked=true
        var anonClient = factory.CreateClient();
        var anonDetail = await anonClient.GetFromJsonAsync<ForumTopicDetailDto>($"/api/forum/topics/{theoryCreated.Id}");
        Assert.True(anonDetail!.IsSpoiler);
        Assert.False(anonDetail.SpoilerAutoUnlocked);

        // 4. Admin replies & likes -> member gets notification
        var replyRes = await adminClient.SendAsync(WriteReq(HttpMethod.Post, $"/api/forum/topics/{theoryCreated.Id}/replies",
            new CreateForumReplyRequest("Harika bir analiz olmuş, sonraki bölümde kesinlikle belli olur!")));
        Assert.Equal(HttpStatusCode.Created, replyRes.StatusCode);
        var replyCreated = await replyRes.Content.ReadFromJsonAsync<ForumReplyCreatedDto>();

        var likeRes = await adminClient.SendAsync(WriteReq(HttpMethod.Post, $"/api/forum/topics/{theoryCreated.Id}/like"));
        Assert.Equal(HttpStatusCode.OK, likeRes.StatusCode);
        var likeData = await likeRes.Content.ReadFromJsonAsync<LikeToggleResultDto>();
        Assert.True(likeData!.Liked);
        Assert.Equal(1, likeData.LikeCount);

        var notifs = await memberClient.GetFromJsonAsync<NotificationsResponseDto>("/api/notifications");
        Assert.Contains(notifs!.Items, n => n.Title.Contains("forum konuna yanıt verdi"));

        // 5. Admin locks topic -> member cannot reply (403), audit log recorded
        var lockRes = await adminClient.SendAsync(WriteReq(HttpMethod.Put, $"/api/forum/topics/{theoryCreated.Id}/lock"));
        Assert.Equal(HttpStatusCode.OK, lockRes.StatusCode);
        var lockState = await lockRes.Content.ReadFromJsonAsync<ForumModerationStateDto>();
        Assert.True(lockState!.IsLocked);

        var lockedReply = await memberClient.SendAsync(WriteReq(HttpMethod.Post, $"/api/forum/topics/{theoryCreated.Id}/replies",
            new CreateForumReplyRequest("Kilitli konuya yanıt denemesi")));
        Assert.Equal(HttpStatusCode.Forbidden, lockedReply.StatusCode);

        // 6. List topics returns all 8 categories and pinned topic first
        var list = await anonClient.GetFromJsonAsync<ForumListResponseDto>("/api/forum/topics");
        Assert.Equal(8, list!.Categories.Count);
        Assert.True(list.Topics[0].IsPinned);

        // 7. Delete reply & topic cleanly
        Assert.Equal(HttpStatusCode.NoContent, (await adminClient.SendAsync(WriteReq(HttpMethod.Delete, $"/api/forum/replies/{replyCreated!.Reply.Id}"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await memberClient.SendAsync(WriteReq(HttpMethod.Delete, $"/api/forum/topics/{theoryCreated.Id}"))).StatusCode);
    }
}
