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

public static class PortalEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapPost("/register-donor", (JsonElement j) => Safe(() =>
        {
            var pw = Str(j, "password");
            if (pw.Length < 8) return Results.BadRequest(new { error = "weak" });
            if ((int)S("SELECT COUNT(*) FROM App_User WHERE Username=@u", ("@u", Str(j, "username")))! > 0) return Results.BadRequest(new { error = "duplicate" });
            var full = Str(j, "name").Trim();
            var sp = full.IndexOf(' ');
            var first = sp > 0 ? full[..sp] : full;
            var last = sp > 0 ? full[(sp + 1)..] : "-";
            var did = (int)S("INSERT Donor(National_ID,First_Name,Last_Name,Date_Of_Birth,Gender,ABO_Group,Rh_Factor,Contact_Number) OUTPUT INSERTED.Donor_ID VALUES(@n,@f,@l,@d,@g,@a,@r,@c)",
                ("@n", Str(j, "nid")), ("@f", first), ("@l", last), ("@d", Str(j, "dob")), ("@g", Str(j, "gender")), ("@a", Str(j, "abo")), ("@r", Str(j, "rh")), ("@c", Str(j, "phone")))!;
            var uid = CreateUser(Str(j, "username"), pw, full, "Donor", null, null, null);
            S("UPDATE App_User SET Donor_ID=@d WHERE User_ID=@u", ("@d", did), ("@u", uid));
            return Results.Ok();
        }));
        api.MapGet("/donor/me", (ClaimsPrincipal u) =>
        {
            var id = int.Parse(u.FindFirstValue("donor")!);
            var profile = Q("SELECT First_Name+' '+Last_Name name,ABO_Group+Rh_Factor grp,Points points,Eligibility_Status status FROM Donor WHERE Donor_ID=@i", ("@i", id))[0];
            var history = Q("SELECT e.Collection_Timestamp time,bc.Center_Name center,e.Volume_Collected_mL volume,e.Deferral_Reason reason FROM Donation_Encounter e JOIN Blood_Center bc ON bc.Center_ID=e.Center_ID WHERE e.Donor_ID=@i ORDER BY e.Collection_Timestamp DESC", ("@i", id));
            var last = S("SELECT MAX(Collection_Timestamp) FROM Donation_Encounter WHERE Donor_ID=@i AND Volume_Collected_mL>0", ("@i", id));
            return Results.Ok(new { profile, history, next = last is DateTime t ? (DateTime?)t.AddDays(56) : null });
        }).RequireAuthorization(p => p.RequireRole("Donor"));
        api.MapGet("/rewards", () => Results.Ok(Q("SELECT Reward_ID id,Title_En en,Title_Ar ar,Partner partner,Points_Cost cost,Stock stock FROM Reward ORDER BY Points_Cost"))).RequireAuthorization();
        api.MapPost("/rewards/{id:int}/redeem", (int id, ClaimsPrincipal u) =>
        {
            var d = int.Parse(u.FindFirstValue("donor")!);
            var r = Q("SELECT Points_Cost c FROM Reward WHERE Reward_ID=@r", ("@r", id));
            if (r.Count == 0) return Results.NotFound();
            var cost = (int)r[0]["c"]!;
            if (S("UPDATE Donor SET Points=Points-@c OUTPUT INSERTED.Points WHERE Donor_ID=@d AND Points>=@c", ("@c", cost), ("@d", d)) == null)
                return Results.BadRequest(new { error = "points" });
            if (S("UPDATE Reward SET Stock=Stock-1 OUTPUT INSERTED.Stock WHERE Reward_ID=@r AND Stock>0", ("@r", id)) == null)
            {
                S("UPDATE Donor SET Points=Points+@c WHERE Donor_ID=@d", ("@c", cost), ("@d", d));
                return Results.BadRequest(new { error = "stock" });
            }
            var code = "HL-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(4));
            S("INSERT Voucher(Code,Reward_ID,Donor_ID) VALUES(@c,@r,@d)", ("@c", code), ("@r", id), ("@d", d));
            return Results.Ok(new { code });
        }).RequireAuthorization(p => p.RequireRole("Donor"));
        api.MapGet("/vouchers", (ClaimsPrincipal u) => Results.Ok(Q("SELECT v.Code code,r.Title_En en,r.Title_Ar ar,r.Partner partner,v.Issued_At issued FROM Voucher v JOIN Reward r ON r.Reward_ID=v.Reward_ID WHERE v.Donor_ID=@d ORDER BY v.Issued_At DESC", ("@d", int.Parse(u.FindFirstValue("donor")!))))).RequireAuthorization(p => p.RequireRole("Donor"));
        api.MapPost("/alerts", (JsonElement j, ClaimsPrincipal u) => Safe(() =>
        {
            S("INSERT Emergency_Alert(ABO_Group,Rh_Factor,Message,Created_By) VALUES(@a,@r,@m,@u)",
                ("@a", Str(j, "abo")), ("@r", Str(j, "rh")), ("@m", Str(j, "message")), ("@u", int.Parse(u.FindFirstValue("uid")!)));
            return Results.Ok();
        })).RequireAuthorization(p => p.RequireRole("Specialist", "Admin"));
        api.MapGet("/alerts/active", (ClaimsPrincipal u) =>
        {
            var d = u.IsInRole("Donor") ? int.Parse(u.FindFirstValue("donor")!) : (int?)null;
            return Results.Ok(Q("SELECT a.ABO_Group+a.Rh_Factor grp,a.Message msg,a.Created_At time FROM Emergency_Alert a WHERE a.Created_At>DATEADD(HOUR,-24,SYSDATETIME()) AND (@d IS NULL OR EXISTS(SELECT 1 FROM Donor x WHERE x.Donor_ID=@d AND x.ABO_Group=a.ABO_Group AND x.Rh_Factor=a.Rh_Factor)) ORDER BY a.Created_At DESC", ("@d", d)));
        }).RequireAuthorization();
    }
}
