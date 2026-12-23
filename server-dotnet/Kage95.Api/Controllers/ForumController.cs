using Kage95.Api.DTOs;
using Kage95.Api.Middleware;
using Kage95.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Kage95.Api.Controllers;

/// <summary>KAGE95 Topluluk Forumu: 8 Kanji kategorisi, konu açma, yanıtlar, beğeni, sabitleme ve kilitleme.</summary>
[ApiController]
[Route("api/forum")]
[Tags("Forum (Topluluk Forumu)")]
public class ForumController(ForumService forum) : ControllerBase
{
    /// <summary>Forum kategorilerini ve filtrelenmiş/sıralanmış konuları listeler. sort: activity | newest | popular.</summary>
    [HttpGet("topics")]
    public async Task<ActionResult<ForumListResponseDto>> ListTopics(
        [FromQuery] string? category = null,
        [FromQuery] string? q = null,
        [FromQuery] string? sort = "activity",
        [FromQuery] uint? mangaId = null,
        [FromQuery] int page = 1)
    {
        var result = await forum.ListTopicsAsync(category, q, sort, mangaId, page, HttpContext.GetCurrentUser());
        return Ok(result);
    }

    /// <summary>Tek bir forum konusunun detayını ve tüm yanıtlarını getirir.</summary>
    [HttpGet("topics/{id:int}")]
    public async Task<ActionResult<ForumTopicDetailDto>> GetTopic(uint id)
    {
        var result = await forum.GetTopicDetailAsync(id, HttpContext.GetCurrentUser());
        return Ok(result);
    }

    /// <summary>Yeni bir forum konusu açar (Duyuru kategorisi sadece Admin/Mod).</summary>
    [HttpPost("topics")]
    [EnableRateLimiting("write")]
    public async Task<ActionResult<ForumTopicCreatedDto>> CreateTopic([FromBody] CreateForumTopicRequest input)
    {
        var user = HttpContext.RequireNotMuted();
        var created = await forum.CreateTopicAsync(user, input);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    /// <summary>Bir forum konusuna yanıt yazar ve konu sahibine bildirim gönderir.</summary>
    [HttpPost("topics/{id:int}/replies")]
    [EnableRateLimiting("write")]
    public async Task<ActionResult<ForumReplyCreatedDto>> CreateReply(uint id, [FromBody] CreateForumReplyRequest input)
    {
        var user = HttpContext.RequireNotMuted();
        var created = await forum.CreateReplyAsync(user, id, input);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    /// <summary>Bir forum konusunu beğenir veya beğeniyi geri alır.</summary>
    [HttpPost("topics/{id:int}/like")]
    [EnableRateLimiting("write")]
    public async Task<ActionResult<LikeToggleResultDto>> ToggleLike(uint id)
    {
        var user = HttpContext.RequireCurrentUser();
        return Ok(await forum.ToggleTopicLikeAsync(user, id));
    }

    /// <summary>Konu sahibinin veya Admin/Mod’un forum konusunu düzenlemesini sağlar.</summary>
    [HttpPut("topics/{id:int}")]
    [EnableRateLimiting("write")]
    public async Task<ActionResult<ForumTopicDetailDto>> UpdateTopic(uint id, [FromBody] UpdateForumTopicRequest input)
    {
        var user = HttpContext.RequireNotMuted();
        return Ok(await forum.UpdateTopicAsync(user, id, input));
    }

    /// <summary>Yanıt sahibinin veya Admin/Mod’un forum yanıtını düzenlemesini sağlar.</summary>
    [HttpPut("replies/{id:int}")]
    [EnableRateLimiting("write")]
    public async Task<ActionResult<ForumReplyDto>> UpdateReply(uint id, [FromBody] UpdateForumReplyRequest input)
    {
        var user = HttpContext.RequireNotMuted();
        return Ok(await forum.UpdateReplyAsync(user, id, input));
    }

    /// <summary>Bir forum yanıtını beğenir veya beğeniyi geri alır.</summary>
    [HttpPost("replies/{id:int}/like")]
    [EnableRateLimiting("write")]
    public async Task<ActionResult<LikeToggleResultDto>> ToggleReplyLike(uint id)
    {
        var user = HttpContext.RequireCurrentUser();
        return Ok(await forum.ToggleReplyLikeAsync(user, id));
    }

    /// <summary>Konu sahibi veya Admin/Mod bir yanıtı 'En İyi Yanıt' olarak işaretler ya da kaldırır.</summary>
    [HttpPut("topics/{id:int}/accept/{replyId:int}")]
    [EnableRateLimiting("write")]
    public async Task<ActionResult<ForumAcceptedReplyDto>> ToggleAcceptReply(uint id, uint replyId)
    {
        var user = HttpContext.RequireCurrentUser();
        return Ok(await forum.ToggleAcceptReplyAsync(user, id, replyId));
    }

    /// <summary>Yetkili (Admin/Mod): konuyu sabitler (pin) veya kilitler (lock).</summary>
    [HttpPut("topics/{id:int}/{flag}")]
    [EnableRateLimiting("write")]
    public async Task<ActionResult<ForumModerationStateDto>> ToggleFlag(uint id, string flag)
    {
        var staff = HttpContext.RequireStaff();
        return Ok(await forum.ToggleModerationFlagAsync(staff, id, flag));
    }

    /// <summary>Konu sahibinin veya Admin/Mod’un forum konusunu silmesini sağlar.</summary>
    [HttpDelete("topics/{id:int}")]
    [EnableRateLimiting("write")]
    public async Task<IActionResult> DeleteTopic(uint id)
    {
        var user = HttpContext.RequireCurrentUser();
        await forum.DeleteTopicAsync(user, id);
        return NoContent();
    }

    /// <summary>Yanıt sahibinin veya Admin/Mod’un forum yanıtını silmesini sağlar.</summary>
    [HttpDelete("replies/{id:int}")]
    [EnableRateLimiting("write")]
    public async Task<IActionResult> DeleteReply(uint id)
    {
        var user = HttpContext.RequireCurrentUser();
        await forum.DeleteReplyAsync(user, id);
        return NoContent();
    }
}
