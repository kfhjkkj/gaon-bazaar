using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;

namespace GaonBazaar.Api.Services;

public sealed record GooglePlaceRating(decimal? Rating, int? RatingsCount, string? MapsUrl, decimal? Latitude, decimal? Longitude);

public sealed class GooglePlacesService(HttpClient http, IConfiguration configuration)
{
    public async Task<GooglePlaceRating?> GetRatingAsync(string? placeId, CancellationToken cancellationToken)
    {
        var apiKey = configuration["GooglePlaces:ApiKey"];
        if (string.IsNullOrWhiteSpace(placeId) || string.IsNullOrWhiteSpace(apiKey))
            return null;

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"https://places.googleapis.com/v1/places/{Uri.EscapeDataString(placeId)}");
        request.Headers.Add("X-Goog-Api-Key", apiKey);
        request.Headers.Add("X-Goog-FieldMask", "rating,userRatingCount,googleMapsUri,location");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = document.RootElement;
        var rating = root.TryGetProperty("rating", out var ratingElement)
            && ratingElement.TryGetDecimal(out var ratingValue) ? ratingValue : (decimal?)null;
        var count = root.TryGetProperty("userRatingCount", out var countElement)
            && countElement.TryGetInt32(out var countValue) ? countValue : (int?)null;
        var mapsUrl = root.TryGetProperty("googleMapsUri", out var mapsElement) ? mapsElement.GetString() : null;
        decimal? latitude = null;
        decimal? longitude = null;
        if (root.TryGetProperty("location", out var location)
            && location.TryGetProperty("latitude", out var latitudeElement)
            && latitudeElement.TryGetDecimal(out var latitudeValue)
            && location.TryGetProperty("longitude", out var longitudeElement)
            && longitudeElement.TryGetDecimal(out var longitudeValue))
        {
            latitude = latitudeValue;
            longitude = longitudeValue;
        }
        return new GooglePlaceRating(rating, count, mapsUrl, latitude, longitude);
    }
}
