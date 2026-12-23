using Kage95.Api.DTOs;
using Kage95.Api.Middleware;
using Kage95.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Kage95.Api.Controllers;

/// <summary>Kullanıcı özel manga koleksiyonları (herkese açık veya gizli listeler).</summary>
[ApiController]
[Route("api/collections")]
[Tags("Collections")]
public class CollectionsController(DiscoveryService discovery) : ControllerBase
{
    /// <summary>Herkese açık koleksiyonları veya mine=true ise kullanıcının kendi koleksiyonlarını listeler.</summary>
    [HttpGet]
    public async Task<ActionResult<List<UserCollectionDto>>> List([FromQuery] bool mine = false)
        => Ok(await discovery.ListCollectionsAsync(HttpContext.GetCurrentUser(), mine));

    /// <summary>Yeni bir manga koleksiyonu oluşturur.</summary>
    [HttpPost]
    [EnableRateLimiting("write")]
    public async Task<ActionResult<UserCollectionDto>> Create([FromBody] CreateCollectionRequest input)
    {
        var user = HttpContext.RequireCurrentUser();
        var created = await discovery.CreateCollectionAsync(user, input);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    /// <summary>Mevcut bir koleksiyonun başlığını, açıklamasını veya görünürlüğünü günceller.</summary>
    [HttpPut("{id:int}")]
    [EnableRateLimiting("write")]
    public async Task<ActionResult<UserCollectionDto>> Update(uint id, [FromBody] UpdateCollectionRequest input)
    {
        var user = HttpContext.RequireCurrentUser();
        return Ok(await discovery.UpdateCollectionAsync(user, id, input));
    }

    /// <summary>Koleksiyonu siler.</summary>
    [HttpDelete("{id:int}")]
    [EnableRateLimiting("write")]
    public async Task<IActionResult> Delete(uint id)
    {
        var user = HttpContext.RequireCurrentUser();
        await discovery.DeleteCollectionAsync(user, id);
        return NoContent();
    }

    /// <summary>Koleksiyona manga ve opsiyonel not ekler.</summary>
    [HttpPost("{id:int}/items")]
    [EnableRateLimiting("write")]
    public async Task<ActionResult<UserCollectionDto>> AddItem(uint id, [FromBody] AddCollectionItemRequest input)
    {
        var user = HttpContext.RequireCurrentUser();
        return Ok(await discovery.AddCollectionItemAsync(user, id, input));
    }

    /// <summary>Koleksiyondan manga çıkarır.</summary>
    [HttpDelete("{id:int}/items/{mangaId:int}")]
    [EnableRateLimiting("write")]
    public async Task<ActionResult<UserCollectionDto>> RemoveItem(uint id, uint mangaId)
    {
        var user = HttpContext.RequireCurrentUser();
        return Ok(await discovery.RemoveCollectionItemAsync(user, id, mangaId));
    }
}
