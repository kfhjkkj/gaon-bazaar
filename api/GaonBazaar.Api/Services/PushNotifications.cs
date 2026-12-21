using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using GaonBazaar.Api.Data;
using Google.Apis.Auth.OAuth2;
using Microsoft.EntityFrameworkCore;

namespace GaonBazaar.Api.Services;

public interface IPushNotifications
{
    Task<bool> SendToUsersAsync(IEnumerable<int> userIds, string title, string body, IReadOnlyDictionary<string, string>? data = null);
}

public sealed class FirebasePushNotifications : IPushNotifications
{
    private static readonly object FirebaseLock = new();
    private static FirebaseMessaging? SharedMessaging;
    private static bool ConfigurationChecked;
    private readonly AppDb _db;
    private readonly FirebaseMessaging? _messaging;
    private readonly ILogger<FirebasePushNotifications> _logger;

    public FirebasePushNotifications(AppDb db, IConfiguration configuration, ILogger<FirebasePushNotifications> logger)
    {
        _db = db;
        _logger = logger;
        lock (FirebaseLock)
        {
            if (!ConfigurationChecked)
            {
                var credentials = configuration["Firebase:ServiceAccountJson"];
                if (!string.IsNullOrWhiteSpace(credentials))
                {
                    var app = FirebaseApp.Create(new AppOptions
                    {
                        Credential = GoogleCredential.FromJson(credentials),
                        ProjectId = configuration["Firebase:ProjectId"]
                    }, "GaonBazaar");
                    SharedMessaging = FirebaseMessaging.GetMessaging(app);
                }
                ConfigurationChecked = true;
            }
            _messaging = SharedMessaging;
        }
    }

    public async Task<bool> SendToUsersAsync(
        IEnumerable<int> userIds,
        string title,
        string body,
        IReadOnlyDictionary<string, string>? data = null)
    {
        if (_messaging is null)
        {
            _logger.LogWarning("FCM push is not configured; live in-app notifications remain available.");
            return false;
        }

        var ids = userIds.Distinct().ToArray();
        var tokens = await _db.DeviceTokens
            .Where(token => ids.Contains(token.UserId))
            .Select(token => token.Token)
            .Distinct()
            .ToListAsync();
        if (tokens.Count == 0) return false;

        var result = await _messaging.SendEachForMulticastAsync(new MulticastMessage
        {
            Tokens = tokens,
            Notification = new Notification { Title = title, Body = body },
            Data = data is null ? null : new Dictionary<string, string>(data),
            Android = new AndroidConfig
            {
                Priority = Priority.High,
                Notification = new AndroidNotification { Sound = "default", ChannelId = "deliveries" }
            },
            Apns = new ApnsConfig { Aps = new Aps { Sound = "default" } }
        });

        if (result.FailureCount > 0)
            _logger.LogWarning("FCM reported {FailureCount} failed device notifications.", result.FailureCount);
        return result.SuccessCount > 0;
    }
}
