using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using GaonBazaar.Api.Data;
using GaonBazaar.Api.Models;
using GaonBazaar.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GaonBazaar.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    AppDb db,
    IOtpSender sender,
    TokenService tokens,
    IConfiguration cfg) : ControllerBase
{
    public record SendOtpRequest(string Phone);
    public record VerifyOtpRequest(string Phone, string Code, string? Name, string? Role);

    [HttpPost("send-otp")]
    public async Task<IActionResult> SendOtp(SendOtpRequest req)
    {
        var phone = NormalizePhone(req.Phone);
        if (phone is null) return BadRequest(ApiError.Of("INVALID_PHONE", "Enter a valid 10-digit mobile number"));

        // Limit: 3 OTPs per phone in 10 minutes
        var since = DateTimeOffset.UtcNow.AddMinutes(-10);
        var recent = await db.OtpCodes.CountAsync(o => o.Phone == phone && o.CreatedAt > since);
        if (recent >= 3) return StatusCode(429, ApiError.Of("TOO_MANY_OTP", "Too many OTP requests. Try again later."));

        var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var otp = new OtpCode
        {
            Phone = phone,
            CodeHash = Hash(phone, code),
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5)
        };
        db.OtpCodes.Add(otp);
        await db.SaveChangesAsync();
        await sender.SendAsync(phone, code);
        return Ok(new { sent = true });
    }

    [HttpPost("verify-otp")]
    public async Task<IActionResult> VerifyOtp(VerifyOtpRequest req)
    {
        var phone = NormalizePhone(req.Phone);
        if (phone is null || string.IsNullOrWhiteSpace(req.Code))
            return BadRequest(ApiError.Of("OTP_REQUIRED", "Phone and code are required"));

        var now = DateTimeOffset.UtcNow;
        var otp = await db.OtpCodes
            .Where(o => o.Phone == phone && !o.Used && o.ExpiresAt > now)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync();
        if (otp is null) return BadRequest(ApiError.Of("OTP_EXPIRED", "OTP expired. Request a new one."));
        if (otp.Attempts >= 5) return BadRequest(ApiError.Of("OTP_ATTEMPTS", "Too many wrong attempts. Request a new OTP."));

        var expected = Encoding.UTF8.GetBytes(otp.CodeHash);
        var given = Encoding.UTF8.GetBytes(Hash(phone, req.Code.Trim()));
        if (!CryptographicOperations.FixedTimeEquals(expected, given))
        {
            otp.Attempts++;
            await db.SaveChangesAsync();
            return BadRequest(ApiError.Of("OTP_WRONG", "Wrong OTP"));
        }

        otp.Used = true;
        var user = await db.Users.FirstOrDefaultAsync(u => u.Phone == phone);
        if (!string.IsNullOrWhiteSpace(req.Role)
            && Enum.TryParse<UserRole>(req.Role, true, out var requestedRole))
        {
            if (user is not null && user.Role != requestedRole)
                return BadRequest(ApiError.Of("ROLE_MISMATCH", "This account does not belong to the selected role"));
            if (user is null && requestedRole != UserRole.Customer)
                return BadRequest(ApiError.Of("ROLE_NOT_ASSIGNED", "This account is not assigned to that role"));
        }
        if (user is null)
        {
            user = new User { Phone = phone, Name = req.Name?.Trim(), Role = UserRole.Customer };
            db.Users.Add(user);
        }
        else if (!user.IsActive)
        {
            return Forbid();
        }
        else if (string.IsNullOrWhiteSpace(user.Name) && !string.IsNullOrWhiteSpace(req.Name))
        {
            user.Name = req.Name.Trim();
        }
        await db.SaveChangesAsync();

        return Ok(new
        {
            token = tokens.Create(user),
            user = new { user.Id, user.Name, user.Phone, role = user.Role.ToString() }
        });
    }

    private static string? NormalizePhone(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var digits = Regex.Replace(raw, @"[\s\-]", "");
        if (digits.StartsWith("+91")) digits = digits[3..];
        else if (digits.StartsWith("0")) digits = digits[1..];
        return Regex.IsMatch(digits, @"^[6-9]\d{9}$") ? digits : null;
    }

    private string Hash(string phone, string code)
    {
        using var h = new HMACSHA256(Encoding.UTF8.GetBytes(cfg["Jwt:Key"]!));
        return Convert.ToHexString(h.ComputeHash(Encoding.UTF8.GetBytes($"{phone}:{code}")));
    }
}
