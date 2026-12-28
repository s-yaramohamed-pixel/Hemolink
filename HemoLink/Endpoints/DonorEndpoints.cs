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

public static class DonorEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/donors", () => Results.Ok(Q("SELECT Donor_ID id,First_Name+' '+Last_Name name,ABO_Group+Rh_Factor grp,Contact_Number phone,Eligibility_Status status,Points points,(SELECT COUNT(*) FROM Donation_Encounter e WHERE e.Donor_ID=d.Donor_ID AND e.Volume_Collected_mL>0) donations FROM Donor d ORDER BY Points DESC"))).RequireAuthorization();
        api.MapPost("/donors", (JsonElement j) => Safe(() =>
        {
            S("INSERT Donor(National_ID,First_Name,Last_Name,Date_Of_Birth,Gender,ABO_Group,Rh_Factor,Contact_Number) VALUES(@n,@f,@l,@d,@g,@a,@r,@c)",
                ("@n", Str(j, "nid")), ("@f", Str(j, "first")), ("@l", Str(j, "last")), ("@d", Str(j, "dob")), ("@g", Str(j, "gender")), ("@a", Str(j, "abo")), ("@r", Str(j, "rh")), ("@c", Str(j, "phone")));
            return Results.Ok();
        })).RequireAuthorization(p => p.RequireRole("Specialist", "Admin"));
        api.MapPost("/donations", (JsonElement j) => Safe(() =>
        {
            var donor = IntOrNull(j, "donor");
            var sys = IntOrNull(j, "sys") ?? 0; var dia = IntOrNull(j, "dia") ?? 0;
            var hb = decimal.Parse(Str(j, "hb"), System.Globalization.CultureInfo.InvariantCulture);
            var wt = decimal.Parse(Str(j, "weight"), System.Globalization.CultureInfo.InvariantCulture);
            var last = S("SELECT MAX(Collection_Timestamp) FROM Donation_Encounter WHERE Donor_ID=@d AND Volume_Collected_mL>0", ("@d", donor));
            string? reason = null;
            if (hb < 12.5m) reason = "LowHemoglobin";
            else if (wt < 50) reason = "LowWeight";
            else if (sys < 90 || sys > 180 || dia < 50 || dia > 100) reason = "BloodPressure";
            else if (last is DateTime t && (DateTime.Now - t).TotalDays < 56) reason = "RecentDonation";
            var vol = reason == null ? 450 : 0;
            var eid = (int)S("INSERT Donation_Encounter(Donor_ID,Center_ID,Systolic_BP,Diastolic_BP,Hemoglobin_g_dL,Body_Weight_Kg,Volume_Collected_mL,Deferral_Reason) OUTPUT INSERTED.Encounter_ID VALUES(@d,@c,@s,@di,@h,@w,@v,@r)",
                ("@d", donor), ("@c", IntOrNull(j, "center")), ("@s", sys), ("@di", dia), ("@h", hb), ("@w", wt), ("@v", vol), ("@r", reason))!;
            if (reason != null)
            {
                S("UPDATE Donor SET Eligibility_Status='Deferred' WHERE Donor_ID=@d", ("@d", donor));
                return Results.Ok(new { deferred = true, reason });
            }
            S("UPDATE Donor SET Points=Points+50,Eligibility_Status='Eligible' WHERE Donor_ID=@d", ("@d", donor));
            var barcodes = new List<string>();
            foreach (var comp in new[] { 1, 2, 3 })
            {
                var bc = "HL" + DateTime.UtcNow.ToString("yyMMddHHmmss") + eid + comp;
                S("INSERT Blood_Unit(Unit_Barcode,Encounter_ID,Component_Type_ID,Storage_Unit_ID,Extraction_Date,Expiry_Date,Volume_mL) SELECT @b,@e,@c,(SELECT TOP 1 s.Storage_Unit_ID FROM Storage_Unit s JOIN Donation_Encounter de ON de.Center_ID=s.Center_ID WHERE de.Encounter_ID=@e AND ((@c=1 AND s.Unit_Type='Walk-In Refrigerator') OR (@c=2 AND s.Unit_Type='Platelet Agitator') OR (@c IN(3,4) AND s.Unit_Type='Ultra-Low Freezer') OR s.Unit_Type='Walk-In Refrigerator') ORDER BY CASE WHEN (@c=1 AND s.Unit_Type='Walk-In Refrigerator') OR (@c=2 AND s.Unit_Type='Platelet Agitator') OR (@c IN(3,4) AND s.Unit_Type='Ultra-Low Freezer') THEN 0 ELSE 1 END,s.Storage_Unit_ID),CAST(GETDATE() AS DATE),DATEADD(DAY,Standard_Shelf_Life_Days,GETDATE()),@v FROM Component_Type WHERE Component_Type_ID=@c",
                    ("@b", bc), ("@e", eid), ("@c", comp), ("@v", comp == 1 ? 250 : 100));
                barcodes.Add(bc);
            }
            return Results.Ok(new { deferred = false, barcodes });
        })).RequireAuthorization(p => p.RequireRole("Specialist", "Admin"));
    }
}
