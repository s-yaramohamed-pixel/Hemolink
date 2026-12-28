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

public static class LogisticsEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/shipments", () => Results.Ok(Q("SELECT s.Shipment_ID id,c.Center_Name center,h.Facility_Name hospital,s.Transport_Cooler_Barcode cooler,s.Dispatch_Timestamp dispatched,s.Delivery_Timestamp delivered,s.Cold_Chain_Integrity_Verified ok FROM Transfer_Shipment s JOIN Blood_Center c ON c.Center_ID=s.Dispatch_Center_ID JOIN Hospital_Facility h ON h.Hospital_ID=s.Destination_Hospital_ID ORDER BY s.Dispatch_Timestamp DESC"))).RequireAuthorization();
        api.MapGet("/storage", () => Results.Ok(Q("SELECT s.Storage_Unit_ID id,c.Center_Name center,s.Unit_Type type,s.Target_Temp_C target,s.Current_Temp_C current,s.Operational_Status status,(SELECT COUNT(*) FROM Blood_Unit u WHERE u.Storage_Unit_ID=s.Storage_Unit_ID) bags,s.Max_Bag_Capacity cap FROM Storage_Unit s JOIN Blood_Center c ON c.Center_ID=s.Center_ID"))).RequireAuthorization();
        api.MapPost("/storage/temp", (JsonElement j) => Safe(() =>
        {
            var id = IntOrNull(j, "id");
            var temp = decimal.Parse(Str(j, "temp"), System.Globalization.CultureInfo.InvariantCulture);
            var before = (int)S("SELECT COUNT(*) FROM Blood_Unit WHERE Storage_Unit_ID=@i AND Current_Status IN('Available','Reserved')", ("@i", id))!;
            S("UPDATE Storage_Unit SET Current_Temp_C=@t WHERE Storage_Unit_ID=@i", ("@t", temp), ("@i", id));
            var breach = (int)S("SELECT COUNT(*) FROM Storage_Unit WHERE Storage_Unit_ID=@i AND Operational_Status='Breach'", ("@i", id))! > 0;
            return Results.Ok(new { breach, quarantined = breach ? before : 0 });
        })).RequireAuthorization(p => p.RequireRole("Specialist", "Admin"));
        api.MapGet("/map", () => Results.Ok(Q("SELECT bc.Center_ID id,bc.Center_Name name,bc.City city,bc.GPS_Latitude lat,bc.GPS_Longitude lon,bc.Contact_Phone phone,(SELECT COUNT(*) FROM vw_Inventory v WHERE v.Center_Name=bc.Center_Name AND v.Current_Status='Available') stock FROM Blood_Center bc"))).RequireAuthorization();
    }
}
