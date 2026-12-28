using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Data.SqlClient;
using static HemoLink.Common.Helpers;
using static HemoLink.Data.Db;
using static HemoLink.Security.Accounts;

namespace HemoLink.Endpoints;

public static class AuthEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapPost("/login", async (JsonElement j, HttpContext h) =>
        {
            var r = Q("SELECT * FROM App_User WHERE Username=@u", ("@u", Str(j, "username")));
            if (r.Count == 0) return Results.Unauthorized();
            var u = r[0];
            if (!CryptographicOperations.FixedTimeEquals(Hash(Str(j, "password"), (byte[])u["Salt"]!), (byte[])u["Password_Hash"]!)) return Results.Unauthorized();
            var id = new ClaimsIdentity(new[]
            {
                new Claim("uid", u["User_ID"]!.ToString()!), new Claim(ClaimTypes.Name, (string)u["Full_Name"]!), new Claim(ClaimTypes.Role, (string)u["Role"]!),
                new Claim("hospital", u["Hospital_ID"]?.ToString() ?? ""), new Claim("physician", u["Physician_ID"]?.ToString() ?? ""), new Claim("center", u["Center_ID"]?.ToString() ?? ""), new Claim("donor", u["Donor_ID"]?.ToString() ?? "")
            }, CookieAuthenticationDefaults.AuthenticationScheme);
            await h.SignInAsync(new ClaimsPrincipal(id));
            return Results.Ok(new { name = u["Full_Name"], role = u["Role"] });
        });
        api.MapPost("/logout", async (HttpContext h) => { await h.SignOutAsync(); return Results.Ok(); });
        api.MapGet("/me", (ClaimsPrincipal u) => u.Identity?.IsAuthenticated == true ? Results.Ok(new { name = u.Identity.Name, role = u.FindFirstValue(ClaimTypes.Role) }) : Results.Unauthorized());
        api.MapGet("/lookups", (ClaimsPrincipal u) => Results.Ok(new
        {
            centers = Q("SELECT Center_ID id,Center_Name name FROM Blood_Center ORDER BY 2"),
            hospitals = Q("SELECT Hospital_ID id,Facility_Name name FROM Hospital_Facility ORDER BY 2"),
            components = Q("SELECT Component_Type_ID id,Component_Name name FROM Component_Type ORDER BY 2"),
            physicians = Q("SELECT Physician_ID id,Full_Name name,Hospital_ID hid FROM Physician ORDER BY 2"),
            donors = u.Identity?.IsAuthenticated != true ? new List<Dictionary<string, object?>>() : Q("SELECT Donor_ID id,First_Name+' '+Last_Name+' ('+ABO_Group+Rh_Factor+')' name FROM Donor ORDER BY 2")
        }));
        api.MapPost("/register", (JsonElement j) => Safe(() =>
        {
            var role = Str(j, "role");
            if (role != "Specialist" && role != "Physician") return Results.BadRequest(new { error = "role" });
            var pw = Str(j, "password");
            if (pw.Length < 8) return Results.BadRequest(new { error = "weak" });
            CreateUser(Str(j, "username"), pw, Str(j, "name"), role, IntOrNull(j, "center"), IntOrNull(j, "hospital"), IntOrNull(j, "physician"));
            return Results.Ok();
        }));
        api.MapPost("/password", (JsonElement j, ClaimsPrincipal u) =>
        {
            var id = int.Parse(u.FindFirstValue("uid")!);
            var r = Q("SELECT * FROM App_User WHERE User_ID=@i", ("@i", id))[0];
            if (!CryptographicOperations.FixedTimeEquals(Hash(Str(j, "old"), (byte[])r["Salt"]!), (byte[])r["Password_Hash"]!)) return Results.BadRequest(new { error = "old" });
            var np = Str(j, "new");
            if (np.Length < 8) return Results.BadRequest(new { error = "weak" });
            var salt = RandomNumberGenerator.GetBytes(16);
            S("UPDATE App_User SET Password_Hash=@h,Salt=@s WHERE User_ID=@i", ("@h", Hash(np, salt)), ("@s", salt), ("@i", id));
            return Results.Ok();
        }).RequireAuthorization();
    }
}
