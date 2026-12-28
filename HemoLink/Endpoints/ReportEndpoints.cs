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

public static class ReportEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/dashboard", () => Results.Ok(new
        {
            available = S("SELECT COUNT(*) FROM Blood_Unit WHERE Current_Status='Available'"),
            quarantine = S("SELECT COUNT(*) FROM Blood_Unit WHERE Current_Status='Quarantine'"),
            nearExpiry = S("SELECT COUNT(*) FROM Blood_Unit WHERE Current_Status='Available' AND Expiry_Date<=DATEADD(DAY,5,GETDATE())"),
            pending = S("SELECT COUNT(*) FROM Blood_Requisition WHERE Fulfillment_Status='Pending'"),
            donors = S("SELECT COUNT(*) FROM Donor"),
            byGroup = Q("SELECT ABO_Group+Rh_Factor grp,COUNT(*) n FROM vw_Inventory WHERE Current_Status='Available' GROUP BY ABO_Group,Rh_Factor ORDER BY 1"),
            shortage = Q("SELECT g.grp FROM (VALUES('A+'),('A-'),('B+'),('B-'),('AB+'),('AB-'),('O+'),('O-')) g(grp) LEFT JOIN (SELECT ABO_Group+Rh_Factor grp,COUNT(*) n FROM vw_Inventory WHERE Current_Status='Available' GROUP BY ABO_Group,Rh_Factor) i ON i.grp=g.grp WHERE ISNULL(i.n,0)<3")
        })).RequireAuthorization();
        api.MapGet("/reports", () => Results.Ok(new
        {
            wastage = Q("SELECT c.Component_Name component,COUNT(*) disposed FROM Blood_Unit u JOIN Component_Type c ON c.Component_Type_ID=u.Component_Type_ID WHERE u.Current_Status='Disposed' OR u.Expiry_Date<CAST(GETDATE() AS DATE) GROUP BY c.Component_Name"),
            byCenter = Q("SELECT Center_Name center,COUNT(*) units FROM vw_Inventory WHERE Current_Status='Available' GROUP BY Center_Name"),
            urgency = Q("SELECT Urgency_Tier urgency,Fulfillment_Status status,COUNT(*) n FROM Blood_Requisition GROUP BY Urgency_Tier,Fulfillment_Status"),
            topDonors = Q("SELECT TOP 5 First_Name+' '+Last_Name name,Points points FROM Donor ORDER BY Points DESC"),
            expiring = Q("SELECT TOP 15 Unit_Barcode,Component_Name component,ABO_Group+Rh_Factor grp,Days_Left,Center_Name center FROM vw_Inventory WHERE Current_Status='Available' AND Days_Left BETWEEN 0 AND 7 ORDER BY Days_Left")
        })).RequireAuthorization();
    }
}
