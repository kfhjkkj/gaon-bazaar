namespace GaonBazaar.Api.Services;

/// <summary>
/// The error body every endpoint returns: { code, error, args }.
/// "code" is a fixed word (for example SHOP_CLOSED) that the app translates into Hindi or English.
/// "error" is an English message for developers and logs.
/// "args" holds values the translated text needs, for example { name = "Biryani" }.
/// When you add a new code here, also add "error.&lt;CODE&gt;" to app/src/app/core/i18n/en.ts and hi.ts.
/// </summary>
public static class ApiError
{
    public static object Of(string code, string message, object? args = null) => new { code, error = message, args };
}
