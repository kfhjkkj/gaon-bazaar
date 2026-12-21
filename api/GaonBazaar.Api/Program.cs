using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using GaonBazaar.Api.Data;
using GaonBazaar.Api.Hubs;
using GaonBazaar.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
var cfg = builder.Configuration;
var demoMode = cfg.GetValue<bool>("Demo:UseInMemoryDatabase");
var corsOrigins = cfg.GetSection("Cors:Origins").Get<string[]>() ?? Array.Empty<string>();

if (demoMode && !builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException("The in-memory demo database is only available in Development.");
}

if (!builder.Environment.IsDevelopment() && corsOrigins.Length == 0)
{
    throw new InvalidOperationException("Configure at least one production Cors:Origins value.");
}

builder.Services.AddDbContext<AppDb>(options =>
{
    if (demoMode)
    {
        options.UseInMemoryDatabase("GaonBazaarDemo");
    }
    else
    {
        options.UseSqlServer(cfg.GetConnectionString("Default"));
    }
});

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSignalR();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<IOtpSender, ConsoleOtpSender>();
builder.Services.AddScoped<IPaymentService, DemoPaymentService>();
builder.Services.AddScoped<IImageStorage, AzureBlobImageStorage>();
builder.Services.AddScoped<IPushNotifications, FirebasePushNotifications>();
builder.Services.AddScoped<RiderDispatchService>();
builder.Services.AddHostedService<RiderOfferEscalationService>();
builder.Services.AddHttpClient<GooglePlacesService>();

var jwtKey = cfg["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) && builder.Environment.IsDevelopment())
{
    jwtKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    cfg["Jwt:Key"] = jwtKey;
}
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.StartsWith("SET-IN-", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException("Set Jwt:Key through a secure configuration provider.");
}
if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException("Jwt:Key must be at least 32 bytes.");
}

if (!builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException(
        "Production startup is disabled until a real SMS provider replaces ConsoleOtpSender.");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = cfg["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = cfg["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
        // SignalR sends the token in the query string
        o.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                var token = ctx.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(token) && ctx.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                    ctx.Token = token;
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(corsOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

var app = builder.Build();

if (demoMode)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDb>();
    DemoDataSeeder.Seed(db, cfg);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapControllers();
app.MapHub<OrderHub>("/hubs/orders");

app.Run();
