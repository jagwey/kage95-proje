using System.Net;
using System.Net.Http.Json;
using Kage95.Api.Data;
using Kage95.Api.Data.Entities;
using Kage95.Api.DTOs;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Kage95.Tests;

public class DiscoveryAndForumUpgradeTests
{
    private static HttpRequestMessage WriteReq(HttpMethod method, string url, object? body = null)
    {
        var req = new HttpRequestMessage(method, url);
        req.Headers.Add("X-Kage95", "1");
        if (body is not null) req.Content = JsonContent.Create(body);
        return req;
    }

    [Fact]
    public async Task ForumUpgrades_Edit_ViewCount_ReplyLike_AcceptBestReply_WorkEndToEnd()
    {
        await using var factory = new Kage95TestFactory();
        await factory.SeedMangaAsync();

        var authorClient = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        var helperClient = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

        Assert.Equal(HttpStatusCode.Created, (await authorClient.SendAsync(WriteReq(HttpMethod.Post, "/api/auth/register",
            new RegisterRequest("Eren", "Yazar", "yazar@test.local", "eren_yazar", "SuperSecret123")))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await helperClient.SendAsync(WriteReq(HttpMethod.Post, "/api/auth/register",
            new RegisterRequest("Sena", "Okur", "sena@test.local", "sena_okur", "SuperSecret123")))).StatusCode);

        var createTopic = await authorClient.SendAsync(WriteReq(HttpMethod.Post, "/api/forum/topics",
            new CreateForumTopicRequest("oneri", "Okunacak Aksiyon Önerisi", "İlk içerik metni en az beş karakterdir.")));
        Assert.Equal(HttpStatusCode.Created, createTopic.StatusCode);
        var created = await createTopic.Content.ReadFromJsonAsync<ForumTopicCreatedDto>();

        // 1. View count increments on detail fetches
        var detail1 = await helperClient.GetFromJsonAsync<ForumTopicDetailDto>($"/api/forum/topics/{created!.Id}");
        var detail2 = await helperClient.GetFromJsonAsync<ForumTopicDetailDto>($"/api/forum/topics/{created.Id}");
        Assert.Equal(1, detail1!.ViewCount);
        Assert.Equal(2, detail2!.ViewCount);

        // 2. Non-owner cannot edit topic -> 403; owner can edit -> sets UpdatedAt
        Assert.Equal(HttpStatusCode.Forbidden, (await helperClient.SendAsync(WriteReq(HttpMethod.Put, $"/api/forum/topics/{created.Id}",
            new UpdateForumTopicRequest("Kaçak Başlık", "Yetkisiz düzenleme denemesi")))).StatusCode);

        var editTopicRes = await authorClient.SendAsync(WriteReq(HttpMethod.Put, $"/api/forum/topics/{created.Id}",
            new UpdateForumTopicRequest("Güncel Aksiyon Önerisi", "Düzenlenmiş konu içeriği daha açıklayıcı.", true)));
        Assert.Equal(HttpStatusCode.OK, editTopicRes.StatusCode);
        var editedTopic = await editTopicRes.Content.ReadFromJsonAsync<ForumTopicDetailDto>();
        Assert.Equal("Güncel Aksiyon Önerisi", editedTopic!.Title);
        Assert.True(editedTopic.IsSpoiler);
        Assert.NotNull(editedTopic.UpdatedAt);

        // 3. Helper creates reply, edits it, author likes reply and accepts as best reply -> helper gets notification
        var replyRes = await helperClient.SendAsync(WriteReq(HttpMethod.Post, $"/api/forum/topics/{created.Id}/replies",
            new CreateForumReplyRequest("Kesinlikle Wind Breaker okumalısın.")));
        Assert.Equal(HttpStatusCode.Created, replyRes.StatusCode);
        var replyCreated = await replyRes.Content.ReadFromJsonAsync<ForumReplyCreatedDto>();
        var replyId = replyCreated!.Reply.Id;

        var editReplyRes = await helperClient.SendAsync(WriteReq(HttpMethod.Put, $"/api/forum/replies/{replyId}",
            new UpdateForumReplyRequest("Kesinlikle Wind Breaker ve Vinland Saga okumalısın!", false)));
        Assert.Equal(HttpStatusCode.OK, editReplyRes.StatusCode);
        var editedReply = await editReplyRes.Content.ReadFromJsonAsync<ForumReplyDto>();
        Assert.NotNull(editedReply!.UpdatedAt);

        var replyLikeRes = await authorClient.SendAsync(WriteReq(HttpMethod.Post, $"/api/forum/replies/{replyId}/like"));
        Assert.Equal(HttpStatusCode.OK, replyLikeRes.StatusCode);
        var replyLike = await replyLikeRes.Content.ReadFromJsonAsync<LikeToggleResultDto>();
        Assert.True(replyLike!.Liked);
        Assert.Equal(1, replyLike.LikeCount);

        var acceptRes = await authorClient.SendAsync(WriteReq(HttpMethod.Put, $"/api/forum/topics/{created.Id}/accept/{replyId}"));
        Assert.Equal(HttpStatusCode.OK, acceptRes.StatusCode);
        var accepted = await acceptRes.Content.ReadFromJsonAsync<ForumAcceptedReplyDto>();
        Assert.Equal(replyId, accepted!.AcceptedReplyId);

        var notifs = await helperClient.GetFromJsonAsync<NotificationsResponseDto>("/api/notifications");
        Assert.Contains(notifs!.Items, n => n.Title.Contains("En İyi Yanıt"));

        // Toggle accept off
        var unacceptRes = await authorClient.SendAsync(WriteReq(HttpMethod.Put, $"/api/forum/topics/{created.Id}/accept/{replyId}"));
        var unaccepted = await unacceptRes.Content.ReadFromJsonAsync<ForumAcceptedReplyDto>();
        Assert.Null(unaccepted!.AcceptedReplyId);
    }

    [Fact]
    public async Task Announcements_StaffCrud_And_ActiveBanner_RespectRoles()
    {
        await using var factory = new Kage95TestFactory();
        var staffClient = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        var userClient = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

        Assert.Equal(HttpStatusCode.Created, (await staffClient.SendAsync(WriteReq(HttpMethod.Post, "/api/auth/register",
            new RegisterRequest("Mod", "Yonetici", "mod@test.local", "mod_yonetici", "SuperSecret123")))).StatusCode);
        await factory.MakeAdminAsync("mod_yonetici");

        Assert.Equal(HttpStatusCode.Created, (await userClient.SendAsync(WriteReq(HttpMethod.Post, "/api/auth/register",
            new RegisterRequest("Normal", "Uye", "uye@test.local", "normal_uye", "SuperSecret123")))).StatusCode);

        // Non-staff forbidden
        Assert.Equal(HttpStatusCode.Forbidden, (await userClient.SendAsync(WriteReq(HttpMethod.Post, "/api/announcements",
            new CreateAnnouncementRequest("Yetkisiz", "Bu olmamalı.")))).StatusCode);

        // Staff creates active promo banner
        var createRes = await staffClient.SendAsync(WriteReq(HttpMethod.Post, "/api/announcements",
            new CreateAnnouncementRequest("Yeni Özellikler", "Koleksiyonlar ve öneriler yayında!", "promo", true)));
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var ann = await createRes.Content.ReadFromJsonAsync<SiteAnnouncementDto>();

        var activeList = await userClient.GetFromJsonAsync<List<SiteAnnouncementDto>>("/api/announcements/active");
        Assert.Contains(activeList!, a => a.Id == ann!.Id);

        // Toggle inactive -> hidden from active list
        var toggleRes = await staffClient.SendAsync(WriteReq(HttpMethod.Put, $"/api/announcements/{ann!.Id}/toggle"));
        Assert.Equal(HttpStatusCode.OK, toggleRes.StatusCode);
        var toggled = await toggleRes.Content.ReadFromJsonAsync<SiteAnnouncementDto>();
        Assert.False(toggled!.IsActive);

        var activeAfter = await userClient.GetFromJsonAsync<List<SiteAnnouncementDto>>("/api/announcements/active");
        Assert.DoesNotContain(activeAfter!, a => a.Id == ann.Id);

        // Audit logs recorded + delete works
        Assert.Equal(HttpStatusCode.NoContent, (await staffClient.SendAsync(WriteReq(HttpMethod.Delete, $"/api/announcements/{ann.Id}"))).StatusCode);
        var logs = await staffClient.GetFromJsonAsync<List<AuditLogDto>>("/api/admin/audit-logs");
        Assert.Contains(logs!, l => l.Action == "announcement_create");
    }

    [Fact]
    public async Task Collections_And_Recommendations_EnforcePrivacy_And_PersonalizeByGenre()
    {
        await using var factory = new Kage95TestFactory();
        await factory.SeedMangaAsync();

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Kage95DbContext>();
            db.Mangas.AddRange(
                new Manga
                {
                    Id = 2,
                    Title = "Vinland Saga",
                    JapaneseTitle = "ヴィンランド・サガ",
                    Author = "Makoto Yukimura",
                    Genres = ["Tarih", "Dram", "Aksiyon"],
                    Summary = "Thorfinn'in hikayesi.",
                    Cover = "covers/vinland-saga.png",
                    Status = "Devam Ediyor",
                    CatalogRating = 9.5m,
                    Chapters = 216,
                    Year = 2005,
                    Views = "980K",
                    Accent = "#4a7c59",
                    CreatedAt = DateTime.UtcNow
                },
                new Manga
                {
                    Id = 3,
                    Title = "Re:ZERO",
                    JapaneseTitle = "Re:ゼロから始める異世界生活",
                    Author = "Tappei Nagatsuki",
                    Genres = ["Fantastik", "Psikolojik"],
                    Summary = "Subaru'nun hikayesi.",
                    Cover = "covers/rezero.png",
                    Status = "Devam Ediyor",
                    CatalogRating = 8.4m,
                    Chapters = 100,
                    Year = 2014,
                    Views = "750K",
                    Accent = "#805ad5",
                    CreatedAt = DateTime.UtcNow
                });
            await db.SaveChangesAsync();
        }

        var ownerClient = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        var otherClient = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

        Assert.Equal(HttpStatusCode.Created, (await ownerClient.SendAsync(WriteReq(HttpMethod.Post, "/api/auth/register",
            new RegisterRequest("Can", "Kurt", "can@test.local", "can_kurt", "SuperSecret123")))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await otherClient.SendAsync(WriteReq(HttpMethod.Post, "/api/auth/register",
            new RegisterRequest("Ada", "Demir", "ada@test.local", "ada_demir", "SuperSecret123")))).StatusCode);

        // Private collection hidden from community list of other user
        var privRes = await ownerClient.SendAsync(WriteReq(HttpMethod.Post, "/api/collections",
            new CreateCollectionRequest("Gizli Listem", "Sadece bana özel", false)));
        Assert.Equal(HttpStatusCode.Created, privRes.StatusCode);
        var privCol = await privRes.Content.ReadFromJsonAsync<UserCollectionDto>();

        var pubRes = await ownerClient.SendAsync(WriteReq(HttpMethod.Post, "/api/collections",
            new CreateCollectionRequest("Aksiyon Seçkisi", "En sevilen dövüş serileri", true)));
        Assert.Equal(HttpStatusCode.Created, pubRes.StatusCode);
        var pubCol = await pubRes.Content.ReadFromJsonAsync<UserCollectionDto>();

        // Add Wind Breaker (#1) to public collection
        var addItemRes = await ownerClient.SendAsync(WriteReq(HttpMethod.Post, $"/api/collections/{pubCol!.Id}/items",
            new AddCollectionItemRequest(1, "Harika karakterler")));
        Assert.Equal(HttpStatusCode.OK, addItemRes.StatusCode);
        var withItem = await addItemRes.Content.ReadFromJsonAsync<UserCollectionDto>();
        Assert.Single(withItem!.Items);

        // Other user sees public collection, NOT private one, and cannot edit owner's collection
        var otherView = await otherClient.GetFromJsonAsync<List<UserCollectionDto>>("/api/collections");
        Assert.Contains(otherView!, c => c.Id == pubCol.Id);
        Assert.DoesNotContain(otherView!, c => c.Id == privCol!.Id);
        Assert.Equal(HttpStatusCode.Forbidden, (await otherClient.SendAsync(WriteReq(HttpMethod.Delete, $"/api/collections/{pubCol.Id}"))).StatusCode);

        // Recommendations: owner favorites Wind Breaker (#1: Aksiyon, Dram) -> recommends Vinland Saga (#2: Tarih, Dram, Aksiyon) first!
        Assert.Equal(HttpStatusCode.OK, (await ownerClient.SendAsync(WriteReq(HttpMethod.Put, "/api/favorites",
            new FavoritesBatchRequest([1])))).StatusCode);

        var recs = await ownerClient.GetFromJsonAsync<List<RecommendedMangaDto>>("/api/mangas/recommendations?limit=5");
        Assert.NotNull(recs);
        Assert.Equal(2, recs!.Count); // excludes #1 which is favorited
        Assert.Equal((uint)2, recs[0].Manga.Id);
        Assert.Contains("Sevdiğin türlerle eşleşiyor", recs[0].Reason);
    }
}
