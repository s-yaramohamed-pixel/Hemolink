using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace HemoLink.Common;

public static class Helpers
{
    public static string Str(JsonElement e, string k) => e.TryGetProperty(k, out var v) ? v.ToString() : "";
    public static int? IntOrNull(JsonElement e, string k) => e.TryGetProperty(k, out var v) && int.TryParse(v.ToString(), out var n) ? n : null;
    public static IResult Safe(Func<IResult> f)
    {
        try { return f(); }
        catch (SqlException ex) when (ex.Number is 2627 or 2601) { return Results.BadRequest(new { error = "duplicate" }); }
        catch (SqlException) { return Results.BadRequest(new { error = "invalid" }); }
        catch (FormatException) { return Results.BadRequest(new { error = "invalid" }); }
    }
}
