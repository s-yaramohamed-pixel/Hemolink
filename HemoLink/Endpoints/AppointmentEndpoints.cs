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

public static class AppointmentEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/slots", (int center) =>
        {
            var booked = Q("SELECT Slot s,COUNT(*) n FROM Appointment WHERE Center_ID=@c AND Status='Booked' AND Slot>SYSDATETIME() GROUP BY Slot", ("@c", center))
                .ToDictionary(x => (DateTime)x["s"]!, x => (int)x["n"]!);
            var list = new List<object>();
            for (var day = 0; day < 7; day++)
                for (var hour = 9; hour < 17; hour++)
                {
                    var s = DateTime.Today.AddDays(day).AddHours(hour);
                    if (s <= DateTime.Now) continue;
                    var free = 3 - (booked.TryGetValue(s, out var n) ? n : 0);
                    if (free > 0) list.Add(new { slot = s.ToString("yyyy-MM-ddTHH:mm:ss"), free });
                }
            return Results.Ok(list);
        }).RequireAuthorization();
        api.MapPost("/appointments", (JsonElement j, ClaimsPrincipal u) => Safe(() =>
        {
            var d = int.Parse(u.FindFirstValue("donor")!);
            var slot = DateTime.Parse(Str(j, "slot"));
            var c = IntOrNull(j, "center");
            if ((int)S("SELECT COUNT(*) FROM Appointment WHERE Donor_ID=@d AND Status='Booked' AND Slot>SYSDATETIME()", ("@d", d))! > 0) return Results.BadRequest(new { error = "already" });
            var last = S("SELECT MAX(Collection_Timestamp) FROM Donation_Encounter WHERE Donor_ID=@d AND Volume_Collected_mL>0", ("@d", d));
            if (last is DateTime t && slot < t.AddDays(56)) return Results.BadRequest(new { error = "notyet" });
            if ((int)S("SELECT COUNT(*) FROM Appointment WHERE Center_ID=@c AND Slot=@s AND Status='Booked'", ("@c", c), ("@s", slot))! >= 3) return Results.BadRequest(new { error = "full" });
            S("INSERT Appointment(Donor_ID,Center_ID,Slot) VALUES(@d,@c,@s)", ("@d", d), ("@c", c), ("@s", slot));
            return Results.Ok();
        })).RequireAuthorization(p => p.RequireRole("Donor"));
        api.MapGet("/appointments/mine", (ClaimsPrincipal u) => Results.Ok(Q("SELECT a.Appointment_ID id,bc.Center_Name center,a.Slot slot,a.Status status FROM Appointment a JOIN Blood_Center bc ON bc.Center_ID=a.Center_ID WHERE a.Donor_ID=@d ORDER BY a.Slot DESC", ("@d", int.Parse(u.FindFirstValue("donor")!))))).RequireAuthorization(p => p.RequireRole("Donor"));
        api.MapPost("/appointments/{id:int}/cancel", (int id, ClaimsPrincipal u) =>
        {
            S("UPDATE Appointment SET Status='Cancelled' WHERE Appointment_ID=@i AND Donor_ID=@d AND Status='Booked'", ("@i", id), ("@d", int.Parse(u.FindFirstValue("donor")!)));
            return Results.Ok();
        }).RequireAuthorization(p => p.RequireRole("Donor"));
        api.MapGet("/appointments/upcoming", () => Results.Ok(Q("SELECT a.Appointment_ID id,a.Slot slot,d.First_Name+' '+d.Last_Name donor,d.ABO_Group+d.Rh_Factor grp,bc.Center_Name center,a.Status status FROM Appointment a JOIN Donor d ON d.Donor_ID=a.Donor_ID JOIN Blood_Center bc ON bc.Center_ID=a.Center_ID WHERE a.Slot>=CAST(SYSDATETIME() AS DATE) AND a.Status<>'Cancelled' ORDER BY a.Slot"))).RequireAuthorization(p => p.RequireRole("Specialist", "Admin"));
        api.MapPost("/appointments/{id:int}/complete", (int id) =>
        {
            S("UPDATE Appointment SET Status='Completed' WHERE Appointment_ID=@i", ("@i", id));
            return Results.Ok();
        }).RequireAuthorization(p => p.RequireRole("Specialist", "Admin"));
    }
}
