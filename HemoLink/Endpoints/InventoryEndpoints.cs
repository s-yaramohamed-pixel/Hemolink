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

public static class InventoryEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/inventory", (string? status) => Results.Ok(Q("SELECT * FROM vw_Inventory WHERE (@s IS NULL OR Current_Status=@s) ORDER BY Expiry_Date", ("@s", string.IsNullOrEmpty(status) ? null : status)))).RequireAuthorization();
        api.MapPost("/units/status", (JsonElement j) =>
        {
            var s = Str(j, "status");
            if (s == "Available" && (int)S("SELECT COUNT(*) FROM Viral_Screening_Assay WHERE Unit_Barcode=@b AND Overall_Certification='Certified'", ("@b", Str(j, "barcode")))! == 0)
                return Results.BadRequest(new { error = "uncertified" });
            S("UPDATE Blood_Unit SET Current_Status=@s WHERE Unit_Barcode=@b", ("@s", s), ("@b", Str(j, "barcode")));
            return Results.Ok();
        }).RequireAuthorization(p => p.RequireRole("Specialist", "Admin"));
        api.MapPost("/screening", (JsonElement j) => Safe(() =>
        {
            var res = new[] { "hiv", "hbv", "hcv", "syphilis" }.Select(k => Str(j, k)).ToArray();
            var cert = res.All(x => x == "Negative") ? "Certified" : "Rejected";
            S("INSERT Viral_Screening_Assay(Unit_Barcode,HIV_Test_Result,HBV_Test_Result,HCV_Test_Result,Syphilis_Test_Result,Overall_Certification) VALUES(@b,@a,@c,@d,@e,@f)",
                ("@b", Str(j, "barcode")), ("@a", res[0]), ("@c", res[1]), ("@d", res[2]), ("@e", res[3]), ("@f", cert));
            S("UPDATE Blood_Unit SET Current_Status=@s WHERE Unit_Barcode=@b", ("@s", cert == "Certified" ? "Available" : "Disposed"), ("@b", Str(j, "barcode")));
            return Results.Ok(new { cert });
        })).RequireAuthorization(p => p.RequireRole("Specialist", "Admin"));
    }
}
