using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using GaonBazaar.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace GaonBazaar.Api.Services;

public class TokenService(IConfiguration cfg)
{
    public string Create(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(cfg["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
        };
        var token = new JwtSecurityToken(
            issuer: cfg["Jwt:Issuer"],
            audience: cfg["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public interface IOtpSender
{
    Task SendAsync(string phone, string code);
}

/// <summary>
/// Development sender: writes the OTP to the log. Before going live, replace this with a real
/// SMS provider (MSG91, Twilio, etc.) that implements IOtpSender.
/// </summary>
public class ConsoleOtpSender(ILogger<ConsoleOtpSender> log) : IOtpSender
{
    public Task SendAsync(string phone, string code)
    {
        log.LogWarning("DEV OTP for {Phone}: {Code}", phone, code);
        return Task.CompletedTask;
    }
}
