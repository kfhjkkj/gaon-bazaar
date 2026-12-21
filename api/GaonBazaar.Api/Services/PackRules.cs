using GaonBazaar.Api.Models;

namespace GaonBazaar.Api.Services;

/// <summary>
/// Items sold in packs (dal, rice, oil...). The item's price is per kg (Weight) or per litre (Volume).
/// Each item says which pack sizes it offers, for example "500,1000" for salt or "25000,50000" for bulk rice.
/// Sizes are grams or millilitres.
/// The app uses the same list and the same rounding.
/// </summary>
public static class PackRules
{
    public static readonly int[] AllSizes = { 250, 500, 1000, 2000, 5000, 10000, 25000, 50000 };

    /// <summary>The sizes an item offers. Empty or invalid text means all sizes.</summary>
    public static int[] Sizes(string? csv)
    {
        var parsed = (csv ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => int.TryParse(s, out var n) ? n : 0)
            .Where(n => AllSizes.Contains(n))
            .Distinct()
            .OrderBy(n => n)
            .ToArray();
        return parsed.Length > 0 ? parsed : AllSizes;
    }

    /// <summary>Clean text to store in the database, for example "500,1000".</summary>
    public static string Normalize(string? csv) => string.Join(",", Sizes(csv));

    public static bool IsOffered(MenuItem item, int? size) =>
        size is not null && Sizes(item.PackSizes).Contains(size.Value);

    /// <summary>Price of one pack, where pricePerUnit is the item's price per kg or per litre.</summary>
    public static decimal PackPrice(decimal pricePerUnit, int size) =>
        Math.Round(pricePerUnit * size / 1000m, 2, MidpointRounding.AwayFromZero);

    /// <summary>"250 g", "1 kg", "500 ml" or "1 L", used in the order line name.</summary>
    public static string Label(int size, PackUnit unit) => unit == PackUnit.Volume
        ? (size < 1000 ? $"{size} ml" : $"{size / 1000} L")
        : (size < 1000 ? $"{size} g" : $"{size / 1000} kg");
}
