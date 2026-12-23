using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Kage95.Api.DTOs;
using Xunit;

namespace Kage95.Tests;

public class RoleApplicationTests
{
    private static HttpRequestMessage WriteReq(HttpMethod method, string url, object? body = null)
    {
        var req = new HttpRequestMessage(method, url);
        req.Headers.Add("X-Kage95", "1");
        if (body is not null) req.Content = JsonContent.Create(body);
        return req;
    }

    [Fact]
    public async Task RegisterAsAuthor_Approve_GrantsCatalogWriteOnly()
    {
        using var factory = new Kage95TestFactory();
        await factory.SeedMangaAsync();

        using var adminClient = factory.CreateClient();
        var adminReg = await adminClient.SendAsync(WriteReq(HttpMethod.Post, "/api/auth/register",
            new RegisterRequest("Admin", "One", "admin1@test.local", "admin_one", "strongpass1234")));
        Assert.Equal(HttpStatusCode.Created, adminReg.StatusCode);
        await factory.MakeAdminAsync("admin_one");

        using var authorClient = factory.CreateClient();
        var authorReg = await authorClient.SendAsync(WriteReq(HttpMethod.Post, "/api/auth/register",
            new RegisterRequest(
                "Yazar", "Aday", "yazar@test.local", "yazar_aday", "strongpass1234",
                ApplyAsAuthor: true,
                ApplicationMessage: "Kendi çizim ve çeviri mangalarımı paylaşmak istiyorum.",
                PortfolioUrl: "https://example.com/portfolio")));
        Assert.Equal(HttpStatusCode.Created, authorReg.StatusCode);
        var authPayload = await authorReg.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.Equal("user", authPayload!.User.Role);

        // Before approval, cannot create manga
        var deniedManga = await authorClient.SendAsync(WriteReq(HttpMethod.Post, "/api/admin/mangas",
            new UpsertMangaRequest("Test Seri", "TEST", "Yazar Aday", ["Aksiyon"], "Özet metin.", "covers/wind-breaker.png", "Devam Ediyor", 8.5m, 1, 2026, "0", "#68c58a")));
        Assert.Equal(HttpStatusCode.Forbidden, deniedManga.StatusCode);

        // Admin sees pending application and approves it
        var apps = await adminClient.GetFromJsonAsync<List<RoleApplicationDto>>("/api/admin/applications");
        Assert.NotNull(apps);
        var app = Assert.Single(apps);
        Assert.Equal("author", app.RequestedRole);
        Assert.Equal("pending", app.Status);
        Assert.Equal("https://example.com/portfolio", app.PortfolioUrl);

        var approveRes = await adminClient.SendAsync(WriteReq(HttpMethod.Post, $"/api/admin/applications/{app.Id}/review",
            new ReviewRoleApplicationRequest("approve", "Hoş geldin!")));
        Assert.Equal(HttpStatusCode.OK, approveRes.StatusCode);
        var approved = await approveRes.Content.ReadFromJsonAsync<RoleApplicationDto>();
        Assert.Equal("approved", approved!.Status);

        // Author can now create manga, edit it, create chapter, and upload image
        var createManga = await authorClient.SendAsync(WriteReq(HttpMethod.Post, "/api/admin/mangas",
            new UpsertMangaRequest("Gölge Rüzgarı", "影風", "Yazar Aday", ["Aksiyon"], "Özgün seri özeti.", "covers/wind-breaker.png", "Devam Ediyor", 8.8m, 1, 2026, "0", "#68c58a")));
        Assert.Equal(HttpStatusCode.Created, createManga.StatusCode);
        var manga = await createManga.Content.ReadFromJsonAsync<MangaDto>();
        Assert.NotNull(manga);

        var editManga = await authorClient.SendAsync(WriteReq(HttpMethod.Put, $"/api/admin/mangas/{manga.Id}",
            new UpsertMangaRequest("Gölge Rüzgarı v2", "影風", "Yazar Aday", ["Aksiyon", "Dram"], "Güncel özet.", "covers/wind-breaker.png", "Devam Ediyor", 9.0m, 2, 2026, "10", "#68c58a")));
        Assert.Equal(HttpStatusCode.OK, editManga.StatusCode);

        var createChapter = await authorClient.SendAsync(WriteReq(HttpMethod.Post, $"/api/admin/mangas/{manga.Id}/chapters",
            new CreateChapterRequest(1, "Başlangıç", ["covers/wind-breaker.png"])));
        Assert.Equal(HttpStatusCode.Created, createChapter.StatusCode);

        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent([137, 80, 78, 71, 13, 10, 26, 10]);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "file", "test.png");
        var uploadReq = new HttpRequestMessage(HttpMethod.Post, "/api/admin/upload") { Content = form };
        uploadReq.Headers.Add("X-Kage95", "1");
        var uploadRes = await authorClient.SendAsync(uploadReq);
        Assert.Equal(HttpStatusCode.OK, uploadRes.StatusCode);

        // Author still CANNOT delete manga or list users/applications
        var delManga = await authorClient.SendAsync(WriteReq(HttpMethod.Delete, $"/api/admin/mangas/{manga.Id}"));
        Assert.Equal(HttpStatusCode.Forbidden, delManga.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await authorClient.GetAsync("/api/admin/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await authorClient.GetAsync("/api/admin/applications")).StatusCode);
    }

    [Fact]
    public async Task ModeratorApplication_DuplicateRejectReapplyApprove_Flow()
    {
        using var factory = new Kage95TestFactory();
        await factory.SeedMangaAsync();

        using var adminClient = factory.CreateClient();
        await adminClient.SendAsync(WriteReq(HttpMethod.Post, "/api/auth/register",
            new RegisterRequest("Admin", "Two", "admin2@test.local", "admin_two", "strongpass1234")));
        await factory.MakeAdminAsync("admin_two");

        using var userClient = factory.CreateClient();
        var reg = await userClient.SendAsync(WriteReq(HttpMethod.Post, "/api/auth/register",
            new RegisterRequest("Uye", "Bir", "uye1@test.local", "uye_bir", "strongpass1234")));
        Assert.Equal(HttpStatusCode.Created, reg.StatusCode);

        // Submit moderator application
        var apply1 = await userClient.SendAsync(WriteReq(HttpMethod.Post, "/api/applications",
            new CreateRoleApplicationRequest("moderator", "Forumda aktifim ve topluluğu desteklemek istiyorum.")));
        Assert.Equal(HttpStatusCode.Created, apply1.StatusCode);
        var dto1 = await apply1.Content.ReadFromJsonAsync<RoleApplicationDto>();

        // Duplicate pending returns 409
        var dup = await userClient.SendAsync(WriteReq(HttpMethod.Post, "/api/applications",
            new CreateRoleApplicationRequest("moderator", "İkinci kez aynı rol için başvuruyorum.")));
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);

        // Admin rejects with note
        var rejectRes = await adminClient.SendAsync(WriteReq(HttpMethod.Post, $"/api/admin/applications/{dto1!.Id}/review",
            new ReviewRoleApplicationRequest("reject", "Biraz daha deneyim kazan.")));
        Assert.Equal(HttpStatusCode.OK, rejectRes.StatusCode);
        var rejected = await rejectRes.Content.ReadFromJsonAsync<RoleApplicationDto>();
        Assert.Equal("rejected", rejected!.Status);
        Assert.Equal("Biraz daha deneyim kazan.", rejected.ReviewNote);

        // Re-apply and approve
        var apply2 = await userClient.SendAsync(WriteReq(HttpMethod.Post, "/api/applications",
            new CreateRoleApplicationRequest("moderator", "Önerinizi dikkate aldım, tekrar başvuruyorum.")));
        Assert.Equal(HttpStatusCode.Created, apply2.StatusCode);
        var dto2 = await apply2.Content.ReadFromJsonAsync<RoleApplicationDto>();

        var approveRes = await adminClient.SendAsync(WriteReq(HttpMethod.Post, $"/api/admin/applications/{dto2!.Id}/review",
            new ReviewRoleApplicationRequest("approve", "Aramıza hoş geldin!")));
        Assert.Equal(HttpStatusCode.OK, approveRes.StatusCode);

        var me = await userClient.GetFromJsonAsync<AuthMeResponse>("/api/auth/me");
        Assert.Equal("moderator", me!.User!.Role);

        var mine = await userClient.GetFromJsonAsync<List<RoleApplicationDto>>("/api/applications/mine");
        Assert.Equal(2, mine!.Count);
        var notifs = await userClient.GetFromJsonAsync<NotificationsResponseDto>("/api/notifications");
        Assert.Contains(notifs!.Items, n => n.Type == "application");
    }
}
