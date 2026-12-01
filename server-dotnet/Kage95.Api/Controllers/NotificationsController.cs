using Kage95.Api.Data;
using Kage95.Api.DTOs;
using Kage95.Api.Middleware;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kage95.Api.Controllers;

/// <summary>Kullanıcı bildirim merkezi uçları.</summary>
[ApiController]
[Route("api/notifications")]
[Tags("Notifications (Bildirimler)")]
public class NotificationsController(Kage95DbContext db) : ControllerBase
{
    /// <summary>Son 30 bildirimi ve okunmamış sayısını döner.</summary>
    [HttpGet]
    public async Task<ActionResult<NotificationsResponseDto>> GetMyNotifications()
    {
        var user = HttpContext.RequireCurrentUser();
        var unreadCount = await db.Notifications.AsNoTracking()
            .CountAsync(n => n.UserId == user.Id && !n.IsRead);
        var items = await db.Notifications.AsNoTracking()
            .Where(n => n.UserId == user.Id)
            .OrderByDescending(n => n.Id)
            .Take(30)
            .Select(n => new NotificationDto(n.Id, n.Type, n.Title, n.Body, n.LinkMangaId, n.IsRead, n.CreatedAt))
            .ToListAsync();

        return Ok(new NotificationsResponseDto(unreadCount, items));
    }

    /// <summary>Tek bir bildirimi okundu olarak işaretler.</summary>
    [HttpPatch("{id:int}/read")]
    public async Task<IActionResult> MarkRead(uint id)
    {
        var user = HttpContext.RequireCurrentUser();
        var item = await db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == user.Id);
        if (item != null && !item.IsRead)
        {
            item.IsRead = true;
            await db.SaveChangesAsync();
        }
        return NoContent();
    }

    /// <summary>Kullanıcının tüm bildirimlerini okundu olarak işaretler.</summary>
    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead()
    {
        var user = HttpContext.RequireCurrentUser();
        var unread = await db.Notifications.Where(n => n.UserId == user.Id && !n.IsRead).ToListAsync();
        if (unread.Count > 0)
        {
            foreach (var n in unread) n.IsRead = true;
            await db.SaveChangesAsync();
        }
        return NoContent();
    }
}
