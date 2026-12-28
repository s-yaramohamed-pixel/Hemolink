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

public static class RequisitionEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/requisitions", (ClaimsPrincipal u) =>
        {
            var h = u.IsInRole("Physician") ? int.Parse(u.FindFirstValue("hospital")!) : (int?)null;
            return Results.Ok(Q("SELECT r.Requisition_ID id,h.Facility_Name hospital,p.Full_Name physician,c.Component_Name component,r.Recipient_ABO+r.Recipient_Rh grp,r.Units_Requested units,r.Urgency_Tier urgency,r.Order_Timestamp time,r.Fulfillment_Status status FROM Blood_Requisition r JOIN Hospital_Facility h ON h.Hospital_ID=r.Hospital_ID JOIN Physician p ON p.Physician_ID=r.Physician_ID JOIN Component_Type c ON c.Component_Type_ID=r.Required_Component_ID WHERE (@h IS NULL OR r.Hospital_ID=@h) ORDER BY CASE r.Urgency_Tier WHEN 'Stat_Trauma' THEN 0 WHEN 'Urgent_Surgical' THEN 1 ELSE 2 END,r.Order_Timestamp", ("@h", h)));
        }).RequireAuthorization();
        api.MapPost("/requisitions", (JsonElement j, ClaimsPrincipal u) => Safe(() =>
        {
            var h = int.Parse(u.FindFirstValue("hospital")!);
            var p = int.Parse(u.FindFirstValue("physician")!);
            S("INSERT Blood_Requisition(Hospital_ID,Physician_ID,Recipient_National_ID,Recipient_ABO,Recipient_Rh,Required_Component_ID,Units_Requested,Urgency_Tier) VALUES(@h,@p,@n,@a,@r,@c,@u,@t)",
                ("@h", h), ("@p", p), ("@n", Str(j, "nid")), ("@a", Str(j, "abo")), ("@r", Str(j, "rh")), ("@c", IntOrNull(j, "component")), ("@u", IntOrNull(j, "units")), ("@t", Str(j, "urgency")));
            return Results.Ok();
        })).RequireAuthorization(p => p.RequireRole("Physician"));
        List<Dictionary<string, object?>>? Matches(int id, string? barcode = null)
        {
            var r = Q("SELECT Recipient_ABO a,Recipient_Rh rh,Required_Component_ID c FROM Blood_Requisition WHERE Requisition_ID=@i", ("@i", id));
            if (r.Count == 0) return null;
            var a = (string)r[0]["a"]!; var rh = (string)r[0]["rh"]!; var comp = (int)r[0]["c"]!;
            var red = new Dictionary<string, string[]> { ["O"] = new[] { "O" }, ["A"] = new[] { "A", "O" }, ["B"] = new[] { "B", "O" }, ["AB"] = new[] { "AB", "A", "B", "O" } };
            var plasma = new Dictionary<string, string[]> { ["O"] = new[] { "O", "A", "B", "AB" }, ["A"] = new[] { "A", "AB" }, ["B"] = new[] { "B", "AB" }, ["AB"] = new[] { "AB" } };
            var groups = string.Join(",", (comp == 1 ? red : plasma)[a].Select(x => "'" + x + "'"));
            var anyRh = comp >= 3 ? 1 : 0;
            return Q($"SELECT TOP 20 v.Unit_Barcode,v.ABO_Group+v.Rh_Factor grp,v.Expiry_Date,v.Days_Left,v.Center_Name FROM vw_Inventory v JOIN Blood_Unit u ON u.Unit_Barcode=v.Unit_Barcode WHERE u.Component_Type_ID=@c AND v.Current_Status='Available' AND v.Days_Left>=0 AND v.ABO_Group IN({groups}) AND (@any=1 OR @rh='+' OR v.Rh_Factor='-') AND (@b IS NULL OR v.Unit_Barcode=@b) ORDER BY CASE WHEN v.ABO_Group=@a AND v.Rh_Factor=@rh THEN 0 ELSE 1 END,v.Expiry_Date",
                ("@c", comp), ("@rh", rh), ("@a", a), ("@any", anyRh), ("@b", barcode));
        }
        api.MapGet("/requisitions/{id:int}/matches", (int id) => Matches(id) is { } list ? Results.Ok(list) : Results.NotFound()).RequireAuthorization();
        api.MapPost("/requisitions/{id:int}/fulfill", (int id, JsonElement j) => Safe(() =>
        {
            var bc = Str(j, "barcode");
            if (Matches(id, bc) is not { Count: > 0 }) return Results.BadRequest(new { error = "invalid" });
            if (S("UPDATE Blood_Unit SET Current_Status='Reserved' OUTPUT INSERTED.Unit_Barcode WHERE Unit_Barcode=@b AND Current_Status='Available'", ("@b", bc)) == null)
                return Results.BadRequest(new { error = "invalid" });
            S("INSERT Crossmatch_Record(Requisition_ID,Unit_Barcode,Crossmatch_Method,Agglutination_Observed,Compatibility_Result) VALUES(@r,@b,'Immediate Spin',0,'Compatible')", ("@r", id), ("@b", bc));
            S("UPDATE Blood_Requisition SET Fulfillment_Status=CASE WHEN (SELECT COUNT(*) FROM Crossmatch_Record WHERE Requisition_ID=@r)>=Units_Requested THEN 'Fulfilled' ELSE 'Partial' END WHERE Requisition_ID=@r", ("@r", id));
            return Results.Ok();
        })).RequireAuthorization(p => p.RequireRole("Specialist", "Admin"));
    }
}
