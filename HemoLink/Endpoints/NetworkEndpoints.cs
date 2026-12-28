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

public static class NetworkEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/network", () => Results.Ok(new
        {
            centers = Q("SELECT bc.Center_ID id,bc.Center_Name name,ISNULL(SUM(CASE WHEN u.Current_Status='Available' THEN 1 ELSE 0 END),0) avail,ISNULL(SUM(CASE WHEN u.Current_Status='Quarantine' THEN 1 ELSE 0 END),0) quar,ISNULL(SUM(CASE WHEN u.Current_Status='Reserved' THEN 1 ELSE 0 END),0) res FROM Blood_Center bc LEFT JOIN Donation_Encounter e ON e.Center_ID=bc.Center_ID LEFT JOIN Blood_Unit u ON u.Encounter_ID=e.Encounter_ID GROUP BY bc.Center_ID,bc.Center_Name ORDER BY bc.Center_ID"),
            hospitals = Q("SELECT h.Hospital_ID id,h.Facility_Name name,(SELECT COUNT(*) FROM Blood_Requisition r WHERE r.Hospital_ID=h.Hospital_ID AND r.Fulfillment_Status<>'Fulfilled') pending,(SELECT COUNT(*) FROM Blood_Requisition r WHERE r.Hospital_ID=h.Hospital_ID AND r.Fulfillment_Status<>'Fulfilled' AND r.Urgency_Tier='Stat_Trauma') stat,(SELECT COUNT(*) FROM Blood_Requisition r WHERE r.Hospital_ID=h.Hospital_ID AND r.Fulfillment_Status<>'Fulfilled' AND r.Urgency_Tier='Urgent_Surgical') urgent,(SELECT COUNT(*) FROM Blood_Requisition r WHERE r.Hospital_ID=h.Hospital_ID AND r.Fulfillment_Status<>'Fulfilled' AND r.Urgency_Tier='Routine') routine FROM Hospital_Facility h ORDER BY h.Hospital_ID"),
            shipments = Q("SELECT Shipment_ID id,Dispatch_Center_ID c,Destination_Hospital_ID h,CASE WHEN Delivery_Timestamp IS NULL THEN 0 ELSE 1 END delivered FROM Transfer_Shipment"),
            storage = Q("SELECT Center_ID c,Unit_Type type,Current_Temp_C cur,Target_Temp_C tgt,Operational_Status st FROM Storage_Unit ORDER BY Storage_Unit_ID"),
    queues = Q("SELECT Urgency_Tier tier,COUNT(*) n FROM Blood_Requisition WHERE Fulfillment_Status<>'Fulfilled' GROUP BY Urgency_Tier"),
            events = Q("SELECT TOP 40 t,k,a,b FROM (SELECT e.Collection_Timestamp t,'donation' k,CAST(bc.Center_Name AS NVARCHAR(100)) a,CAST(CASE WHEN e.Volume_Collected_mL>0 THEN 'accepted' ELSE 'deferred' END AS NVARCHAR(100)) b FROM Donation_Encounter e JOIN Blood_Center bc ON bc.Center_ID=e.Center_ID UNION ALL SELECT r.Order_Timestamp,'request',CAST(h.Facility_Name AS NVARCHAR(100)),CAST(r.Urgency_Tier AS NVARCHAR(100)) FROM Blood_Requisition r JOIN Hospital_Facility h ON h.Hospital_ID=r.Hospital_ID UNION ALL SELECT s.Dispatch_Timestamp,'shipment',CAST(bc.Center_Name AS NVARCHAR(100)),CAST(h.Facility_Name AS NVARCHAR(100)) FROM Transfer_Shipment s JOIN Blood_Center bc ON bc.Center_ID=s.Dispatch_Center_ID JOIN Hospital_Facility h ON h.Hospital_ID=s.Destination_Hospital_ID UNION ALL SELECT l.Logged_At,CASE WHEN l.Breach=1 THEN 'breach' ELSE 'temp' END,CAST(l.Temp_C AS NVARCHAR(100)),CAST(bc.Center_Name AS NVARCHAR(100)) FROM Temperature_Log l JOIN Storage_Unit su ON su.Storage_Unit_ID=l.Storage_Unit_ID JOIN Blood_Center bc ON bc.Center_ID=su.Center_ID) x ORDER BY t DESC")
        })).RequireAuthorization();
    }
}
