using System.Security.Claims;
using GaonBazaar.Api.Data;
using GaonBazaar.Api.Models;
using GaonBazaar.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GaonBazaar.Api.Controllers;

[ApiController]
[Route("api/devices")]
[Authorize]
public class DeviceTokensController(AppDb db) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public record RegisterTokenRequest(string Token);

    [HttpPost("push-token")]
    public async Task<IActionResult> Register(RegisterTokenRequest request)
    {
        var token = request.Token.Trim();
        if (token.Length is < 20 or > 4096)
            return BadRequest(ApiError.Of("PUSH_TOKEN_INVALID", "Push token is invalid"));

        var row = await db.DeviceTokens.FirstOrDefaultAsync(device => device.Token == token);
        if (row is null)
            db.DeviceTokens.Add(new DeviceToken { UserId = UserId, Token = token });
        else
        {
            row.UserId = UserId;
            row.CreatedAt = DateTimeOffset.UtcNow;
        }
        await db.SaveChangesAsync();
        return Ok(new { registered = true });
    }

    [HttpDelete("push-token")]
    public async Task<IActionResult> Remove([FromQuery] string token)
    {
        var row = await db.DeviceTokens.FirstOrDefaultAsync(device => device.UserId == UserId && device.Token == token);
        if (row is not null)
        {
            db.DeviceTokens.Remove(row);
            await db.SaveChangesAsync();
        }
        return NoContent();
    }
}
