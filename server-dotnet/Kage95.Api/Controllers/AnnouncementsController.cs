using Kage95.Api.DTOs;
using Kage95.Api.Middleware;
using Kage95.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Kage95.Api.Controllers;

/// <summary>Site geneli duyuru bandı: aktif duyuruları listeleme ve Admin/Mod yönetimi.</summary>
[ApiController]
[Route("api/announcements")]
[Tags("Announcements")]
public class AnnouncementsController(DiscoveryService discovery) : ControllerBase
{
    /// <summary>Site üst bandında gösterilecek aktif duyuruları döner.</summary>
    [HttpGet("active")]
    public async Task<ActionResult<List<SiteAnnouncementDto>>> GetActive()
        => Ok(await discovery.GetActiveAnnouncementsAsync());

    /// <summary>Yetkili (Admin/Mod): tüm duyuruları listeler.</summary>
    [HttpGet]
    public async Task<ActionResult<List<SiteAnnouncementDto>>> ListAll()
    {
        HttpContext.RequireStaff();
        return Ok(await discovery.ListAllAnnouncementsAsync());
    }

    /// <summary>Yetkili (Admin/Mod): yeni site duyurusu oluşturur.</summary>
    [HttpPost]
    [EnableRateLimiting("write")]
    public async Task<ActionResult<SiteAnnouncementDto>> Create([FromBody] CreateAnnouncementRequest input)
    {
        var staff = HttpContext.RequireStaff();
        var created = await discovery.CreateAnnouncementAsync(staff, input);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    /// <summary>Yetkili (Admin/Mod): duyurunun aktiflik durumunu değiştirir.</summary>
    [HttpPut("{id:int}/toggle")]
    [EnableRateLimiting("write")]
    public async Task<ActionResult<SiteAnnouncementDto>> Toggle(uint id)
    {
        var staff = HttpContext.RequireStaff();
        return Ok(await discovery.ToggleAnnouncementAsync(staff, id));
    }

    /// <summary>Yetkili (Admin/Mod): site duyurusunu siler.</summary>
    [HttpDelete("{id:int}")]
    [EnableRateLimiting("write")]
    public async Task<IActionResult> Delete(uint id)
    {
        var staff = HttpContext.RequireStaff();
        await discovery.DeleteAnnouncementAsync(staff, id);
        return NoContent();
    }
}
