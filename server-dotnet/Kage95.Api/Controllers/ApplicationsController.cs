using Kage95.Api.Data;
using Kage95.Api.Data.Entities;
using Kage95.Api.DTOs;
using Kage95.Api.Middleware;
using Kage95.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Kage95.Api.Controllers;

/// <summary>Yazarlık ve Moderatörlük başvuruları oluşturma, listeleme ve admin onay/red işlemleri.</summary>
[ApiController]
[Route("api")]
[Tags("Role Applications")]
public class ApplicationsController(
    Kage95DbContext db,
    EngagementService engagement
) : ControllerBase
{
    /// <summary>Oturumdaki kullanıcının kendi başvurularını döner.</summary>
    [HttpGet("applications/mine")]
    public async Task<ActionResult<List<RoleApplicationDto>>> GetMine()
    {
        var current = HttpContext.RequireCurrentUser();
        var items = await db.RoleApplications.AsNoTracking()
            .Include(a => a.User)
            .Include(a => a.ReviewedByUser)
            .Where(a => a.UserId == current.Id)
            .OrderByDescending(a => a.Id)
            .ToListAsync();

        return Ok(items.Select(ToDto).ToList());
    }

    /// <summary>Yazarlık (author) veya moderatörlük (moderator) başvurusu gönderir.</summary>
    [HttpPost("applications")]
    [EnableRateLimiting("write")]
    public async Task<ActionResult<RoleApplicationDto>> Create([FromBody] CreateRoleApplicationRequest input)
    {
        var current = HttpContext.RequireNotMuted();
        var requestedRole = (input.RequestedRole ?? "").Trim().ToLowerInvariant();
        if (!ApplicationTypes.All.Contains(requestedRole))
            throw new ApiException(400, "Geçerli başvuru türleri: author, moderator.");

        var message = (input.Message ?? "").Trim();
        if (message.Length is < 10 or > 600)
            throw new ApiException(400, "Başvuru açıklaması 10–600 karakter olmalı.");

        var portfolioUrl = string.IsNullOrWhiteSpace(input.PortfolioUrl) ? null : input.PortfolioUrl.Trim();
        if (portfolioUrl is not null && (portfolioUrl.Length > 300 || !Uri.TryCreate(portfolioUrl, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")))
            throw new ApiException(400, "Portföy bağlantısı geçerli bir http/https adresi olmalı (en fazla 300 karakter).");

        if (current.Role == UserRoles.Admin)
            throw new ApiException(400, "Admin hesabı zaten tüm yetkilere sahip.");
        if (current.Role == requestedRole)
            throw new ApiException(400, requestedRole == ApplicationTypes.Author ? "Zaten yazar yetkin var." : "Zaten moderatör yetkin var.");
        if (current.Role == UserRoles.Moderator && requestedRole == ApplicationTypes.Author)
            throw new ApiException(400, "Moderatör hesabı zaten katalog ve bölüm yönetebilir.");

        var hasPending = await db.RoleApplications.AsNoTracking()
            .AnyAsync(a => a.UserId == current.Id && a.RequestedRole == requestedRole && a.Status == ApplicationStatuses.Pending);
        if (hasPending)
            throw new ApiException(409, "Bu rol için zaten incelenmekte olan bir başvurun var.");

        var app = new RoleApplication
        {
            UserId = current.Id,
            RequestedRole = requestedRole,
            Message = message,
            PortfolioUrl = portfolioUrl,
            Status = ApplicationStatuses.Pending,
            CreatedAt = DateTime.UtcNow
        };
        db.RoleApplications.Add(app);
        await db.SaveChangesAsync();

        var roleName = requestedRole == ApplicationTypes.Author ? "Yazar" : "Moderatör";
        var adminIds = await db.Users.AsNoTracking()
            .Where(u => u.Role == UserRoles.Admin && u.Id != current.Id)
            .Select(u => u.Id)
            .ToListAsync();
        foreach (var adminId in adminIds)
        {
            await engagement.NotifyAsync(adminId, "application",
                $"Yeni {roleName} Başvurusu",
                $"@{current.Username} {roleName.ToLowerInvariant()} başvurusu gönderdi.");
        }

        var loaded = await db.RoleApplications.AsNoTracking()
            .Include(a => a.User)
            .Include(a => a.ReviewedByUser)
            .FirstAsync(a => a.Id == app.Id);

        return StatusCode(StatusCodes.Status201Created, ToDto(loaded));
    }

    /// <summary>Tüm rol başvurularını listeler (Sadece Admin; bekleyenler üstte).</summary>
    [HttpGet("admin/applications")]
    public async Task<ActionResult<List<RoleApplicationDto>>> GetAllForAdmin()
    {
        HttpContext.RequireAdmin();
        var items = await db.RoleApplications.AsNoTracking()
            .Include(a => a.User)
            .Include(a => a.ReviewedByUser)
            .OrderByDescending(a => a.Status == ApplicationStatuses.Pending)
            .ThenByDescending(a => a.Id)
            .ToListAsync();

        return Ok(items.Select(ToDto).ToList());
    }

    /// <summary>Bekleyen bir başvuruyu onaylar veya reddeder (Sadece Admin).</summary>
    [HttpPost("admin/applications/{id:int}/review")]
    public async Task<ActionResult<RoleApplicationDto>> Review(uint id, [FromBody] ReviewRoleApplicationRequest input)
    {
        var admin = HttpContext.RequireAdmin();
        var decision = (input.Decision ?? "").Trim().ToLowerInvariant();
        if (decision is not ("approve" or "reject"))
            throw new ApiException(400, "Geçerli kararlar: approve, reject.");

        var note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();
        if (note is { Length: > 300 })
            throw new ApiException(400, "Değerlendirme notu en fazla 300 karakter olabilir.");

        var app = await db.RoleApplications
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.Id == id)
            ?? throw new ApiException(404, "Başvuru bulunamadı.");

        if (app.Status != ApplicationStatuses.Pending)
            throw new ApiException(409, "Bu başvuru zaten sonuçlandırılmış.");

        var roleName = app.RequestedRole == ApplicationTypes.Author ? "Yazar" : "Moderatör";
        app.ReviewedByUserId = admin.Id;
        app.ReviewNote = note;
        app.ReviewedAt = DateTime.UtcNow;

        if (decision == "approve")
        {
            app.Status = ApplicationStatuses.Approved;
            if (app.User.Role != UserRoles.Admin)
                app.User.Role = app.RequestedRole;

            await db.SaveChangesAsync();
            await engagement.LogAuditAsync(admin, "approve_application", $"@{app.User.Username}",
                $"{roleName} başvurusu onaylandı{(note != null ? " · " + note : "")}");
            await engagement.NotifyAsync(app.UserId, "application",
                $"{roleName} Başvurun Onaylandı!",
                note is null
                    ? $"Tebrikler! Hesabına {roleName} yetkisi tanımlandı."
                    : $"Tebrikler! {roleName} yetkin tanımlandı. Not: {note}");
        }
        else
        {
            app.Status = ApplicationStatuses.Rejected;
            await db.SaveChangesAsync();
            await engagement.LogAuditAsync(admin, "reject_application", $"@{app.User.Username}",
                $"{roleName} başvurusu reddedildi{(note != null ? " · " + note : "")}");
            await engagement.NotifyAsync(app.UserId, "application",
                $"{roleName} Başvurun Sonuçlandı",
                note is null
                    ? $"{roleName} başvurun şu an için onaylanmadı. Daha sonra tekrar başvurabilirsin."
                    : $"{roleName} başvurun onaylanmadı. Not: {note}");
        }

        var loaded = await db.RoleApplications.AsNoTracking()
            .Include(a => a.User)
            .Include(a => a.ReviewedByUser)
            .FirstAsync(a => a.Id == app.Id);

        return Ok(ToDto(loaded));
    }

    private static RoleApplicationDto ToDto(RoleApplication a) => new(
        a.Id,
        a.UserId,
        a.User.Username,
        $"{a.User.FirstName} {a.User.LastName}".Trim(),
        a.User.Role,
        a.RequestedRole,
        a.Message,
        a.PortfolioUrl,
        a.Status,
        a.ReviewedByUser?.Username,
        a.ReviewNote,
        a.CreatedAt,
        a.ReviewedAt
    );
}
