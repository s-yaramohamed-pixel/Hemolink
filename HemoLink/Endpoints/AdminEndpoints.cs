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

public static class AdminEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        var admin = api.MapGroup("/admin").RequireAuthorization(p => p.RequireRole("Admin"));
        admin.MapGet("/users", () => Results.Ok(Q("SELECT Username,Full_Name,Role FROM App_User ORDER BY Role,Username")));
        admin.MapPost("/users", (JsonElement j) => Safe(() =>
        {
            var pw = Str(j, "password");
            if (pw.Length < 8) return Results.BadRequest(new { error = "weak" });
            CreateUser(Str(j, "username"), pw, Str(j, "name"), Str(j, "role"), IntOrNull(j, "center"), IntOrNull(j, "hospital"), IntOrNull(j, "physician"));
            return Results.Ok();
        }));
        admin.MapPost("/hospitals", (JsonElement j) => Safe(() =>
        {
            S("INSERT Hospital_Facility(Facility_Name,Facility_Tier,Emergency_Room_Count,City,Dispatch_Contact_Email,Delivery_Dock_Address) VALUES(@n,@t,@e,@c,@m,@a)",
                ("@n", Str(j, "name")), ("@t", Str(j, "tier")), ("@e", IntOrNull(j, "er") ?? 0), ("@c", Str(j, "city")), ("@m", Str(j, "email")), ("@a", Str(j, "address")));
            return Results.Ok();
        }));
        admin.MapPost("/shipments", (JsonElement j) => Safe(() =>
        {
            S("INSERT Transfer_Shipment(Dispatch_Center_ID,Destination_Hospital_ID,Transport_Cooler_Barcode) VALUES(@c,@h,@b)",
                ("@c", IntOrNull(j, "center")), ("@h", IntOrNull(j, "hospital")), ("@b", "CB" + DateTime.UtcNow.Ticks % 1000000));
            return Results.Ok();
        }));
        admin.MapPost("/shipments/{id:int}/deliver", (int id) => { S("UPDATE Transfer_Shipment SET Delivery_Timestamp=SYSDATETIME() WHERE Shipment_ID=@i", ("@i", id)); return Results.Ok(); });
        admin.MapPost("/rewards", (JsonElement j) => Safe(() =>
        {
            S("INSERT Reward(Title_En,Title_Ar,Partner,Points_Cost,Stock) VALUES(@e,@a,@p,@c,@s)",
                ("@e", Str(j, "en")), ("@a", Str(j, "ar")), ("@p", Str(j, "partner")), ("@c", IntOrNull(j, "cost")), ("@s", IntOrNull(j, "stock")));
            return Results.Ok();
        }));
    }
}
