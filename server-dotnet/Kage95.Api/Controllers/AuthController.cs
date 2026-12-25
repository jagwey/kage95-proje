using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Kage95.Api.Data;
using Kage95.Api.Data.Entities;
using Kage95.Api.DTOs;
using Kage95.Api.Middleware;
using Kage95.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Kage95.Api.Controllers;

/// <summary>Kullanıcı kayıt, giriş, oturum, şifre değiştirme ve çıkış işlemleri.</summary>
[ApiController]
[Route("api/auth")]
[Tags("Auth")]
public partial class AuthController(
    Kage95DbContext db,
    PasswordService passwords,
    PointsService points,
    EngagementService engagement
) : ControllerBase
{
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(7);

    [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$")]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"^[a-z0-9_]{3,24}$")]
    private static partial Regex UsernameRegex();

    /// <summary>Aktif oturumdaki kullanıcı bilgisini döner.</summary>
    [HttpGet("me")]
    public async Task<ActionResult<AuthMeResponse>> Me()
    {
        var user = HttpContext.GetCurrentUser();
        if (user is null) return Ok(new AuthMeResponse(null, 0));

        var earned = await points.AwardDailyLoginAsync(user.Id);
        return Ok(new AuthMeResponse(ToDto(user), earned));
    }

    /// <summary>Yeni kullanıcı hesabı oluşturur ve oturum açar.</summary>
    [HttpPost("register")]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest input)
    {
        var firstName = (input.FirstName ?? "").Trim();
        var lastName = (input.LastName ?? "").Trim();
        var email = (input.Email ?? "").Trim().ToLowerInvariant();
        var username = (input.Username ?? "").Trim().ToLowerInvariant();
        var password = input.Password ?? "";

        if (firstName.Length is < 1 or > 60 || lastName.Length is < 1 or > 60)
            throw new ApiException(400, "Ad ve soyad 1–60 karakter olmalı.");
        if (email.Length > 254 || !EmailRegex().IsMatch(email))
            throw new ApiException(400, "Geçerli bir e-posta gir.");
        if (!UsernameRegex().IsMatch(username))
            throw new ApiException(400, "Kullanıcı adı 3–24 harf, rakam veya alt çizgi içermeli.");
        if (password.Length is < 10 or > 128)
            throw new ApiException(400, "Şifre 10–128 karakter olmalı.");

        string? appMessage = null;
        string? portfolioUrl = null;
        if (input.ApplyAsAuthor)
        {
            appMessage = (input.ApplicationMessage ?? "").Trim();
            if (appMessage.Length is < 10 or > 600)
                throw new ApiException(400, "Yazar başvuru notu 10–600 karakter olmalı.");
            portfolioUrl = string.IsNullOrWhiteSpace(input.PortfolioUrl) ? null : input.PortfolioUrl.Trim();
            if (portfolioUrl is not null && (portfolioUrl.Length > 300 || !Uri.TryCreate(portfolioUrl, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")))
                throw new ApiException(400, "Portföy bağlantısı geçerli bir http/https adresi olmalı (en fazla 300 karakter).");
        }

        var exists = await db.Users.AsNoTracking()
            .AnyAsync(u => u.Email == email || u.Username == username);
        if (exists)
            throw new ApiException(409, "Bu e-posta veya kullanıcı adı zaten kullanılıyor.");

        var hash = await passwords.HashPasswordAsync(password);
        var user = new User
        {
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            Username = username,
            PasswordHash = hash,
            Role = UserRoles.User,
            CreatedAt = DateTime.UtcNow
        };
        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new ApiException(409, "Bu e-posta veya kullanıcı adı zaten kullanılıyor.");
        }

        if (input.ApplyAsAuthor && appMessage is not null)
        {
            db.RoleApplications.Add(new RoleApplication
            {
                UserId = user.Id,
                RequestedRole = ApplicationTypes.Author,
                Message = appMessage,
                PortfolioUrl = portfolioUrl,
                Status = ApplicationStatuses.Pending,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            var adminIds = await db.Users.AsNoTracking()
                .Where(u => u.Role == UserRoles.Admin && u.Id != user.Id)
                .Select(u => u.Id)
                .ToListAsync();
            foreach (var adminId in adminIds)
            {
                await engagement.NotifyAsync(adminId, "application",
                    "Yeni Yazar Başvurusu",
                    $"@{user.Username} kayıt sırasında yazar başvurusu gönderdi.");
            }
        }

        var sessionToken = await StartSessionAsync(user.Id);
        var earned = await points.AwardDailyLoginAsync(user.Id);
        return StatusCode(StatusCodes.Status201Created, new AuthResponse(ToDto(user), earned, sessionToken));
    }

    /// <summary>E-posta veya kullanıcı adı ve şifre ile giriş yapar.</summary>
    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest input)
    {
        var login = (input.Login ?? "").Trim().ToLowerInvariant();
        var password = input.Password ?? "";
        if (login.Length is < 1 or > 254 || password.Length > 128)
            throw new ApiException(400, "Giriş bilgilerini kontrol et.");

        var user = login.Contains('@')
            ? await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == login)
            : await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Username == login);

        var ok = await passwords.VerifyPasswordAsync(password, user?.PasswordHash);
        if (!ok || user is null)
            throw new ApiException(401, "Giriş bilgileri hatalı.");

        if (user.BannedUntil.HasValue && user.BannedUntil.Value > DateTime.UtcNow)
        {
            var reason = string.IsNullOrWhiteSpace(user.BanReason) ? "" : $" Sebep: {user.BanReason}";
            throw new ApiException(403, $"Hesabın {user.BannedUntil.Value:dd.MM.yyyy HH:mm} UTC tarihine kadar askıya alındı.{reason}");
        }

        var sessionToken = await StartSessionAsync(user.Id);
        var earned = await points.AwardDailyLoginAsync(user.Id);
        return Ok(new AuthResponse(ToDto(user), earned, sessionToken));
    }

    /// <summary>Mevcut şifreyi doğrulayarak yeni şifre belirler ve diğer oturumları kapatır.</summary>
    [HttpPost("change-password")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest input)
    {
        var current = HttpContext.RequireCurrentUser();
        var oldPass = input.CurrentPassword ?? "";
        var newPass = input.NewPassword ?? "";
        if (newPass.Length is < 10 or > 128)
            throw new ApiException(400, "Yeni şifre 10–128 karakter olmalı.");

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == current.Id)
            ?? throw new ApiException(404, "Kullanıcı bulunamadı.");

        if (!await passwords.VerifyPasswordAsync(oldPass, user.PasswordHash))
            throw new ApiException(401, "Mevcut şifren hatalı.");

        user.PasswordHash = await passwords.HashPasswordAsync(newPass);

        // Close other sessions and issue a fresh session for current device
        var oldSessions = await db.Sessions.Where(s => s.UserId == user.Id).ToListAsync();
        db.Sessions.RemoveRange(oldSessions);
        await db.SaveChangesAsync();

        await StartSessionAsync(user.Id);
        return NoContent();
    }

    /// <summary>Kullanıcının tüm cihazlardaki aktif oturumlarını sonlandırır.</summary>
    [HttpPost("logout-all")]
    public async Task<IActionResult> LogoutAll()
    {
        var current = HttpContext.RequireCurrentUser();
        var userSessions = await db.Sessions.Where(s => s.UserId == current.Id).ToListAsync();
        if (userSessions.Count > 0)
        {
            db.Sessions.RemoveRange(userSessions);
            await db.SaveChangesAsync();
        }
        if (Request.Headers["X-Kage95-Tab-Auth"].ToString() != "1")
            Response.Cookies.Delete(SecurityAndSessionMiddleware.SessionCookieName, BuildCookieOptions());
        return NoContent();
    }

    /// <summary>Yalnızca bu sekmenin (veya çerez oturumunun) oturumunu sonlandırır; diğer sekmeler açık kalır.</summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var isTabAuth = Request.Headers["X-Kage95-Tab-Auth"].ToString() == "1";
        var token = SecurityAndSessionMiddleware.ExtractBearerToken(Request)
            ?? (!isTabAuth && Request.Cookies.TryGetValue(SecurityAndSessionMiddleware.SessionCookieName, out var cookieToken) ? cookieToken : null);
        if (SecurityAndSessionMiddleware.IsValidToken(token))
        {
            var hash = SecurityAndSessionMiddleware.HashToken(token!);
            var existing = await db.Sessions.FirstOrDefaultAsync(s => s.TokenHash == hash);
            if (existing != null)
            {
                db.Sessions.Remove(existing);
                await db.SaveChangesAsync();
            }
        }

        if (!isTabAuth)
            Response.Cookies.Delete(SecurityAndSessionMiddleware.SessionCookieName, BuildCookieOptions());
        return NoContent();
    }

    private async Task<string> StartSessionAsync(uint userId)
    {
        var isTabAuth = Request.Headers["X-Kage95-Tab-Auth"].ToString() == "1";
        var bytes = RandomNumberGenerator.GetBytes(32);
        var token = Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var hash = SecurityAndSessionMiddleware.HashToken(token);

        db.Sessions.Add(new Session
        {
            TokenHash = hash,
            UserId = userId,
            ExpiresAt = DateTime.UtcNow.Add(SessionLifetime)
        });

        await db.SaveChangesAsync();

        // Only set/overwrite the shared HttpOnly cookie for non-tab clients (e.g., Swagger/tests).
        if (!isTabAuth)
        {
            var options = BuildCookieOptions();
            options.MaxAge = SessionLifetime;
            Response.Cookies.Append(SecurityAndSessionMiddleware.SessionCookieName, token, options);
        }
        return token;
    }

    private CookieOptions BuildCookieOptions() => new()
    {
        HttpOnly = true,
        SameSite = SameSiteMode.Lax,
        Secure = Request.IsHttps,
        Path = "/"
    };

    private static UserDto ToDto(User u) =>
        new(u.Id, u.Username, u.FirstName, u.LastName, u.Email, u.Role, u.Bio, u.AvatarUrl, u.MutedUntil);
}
