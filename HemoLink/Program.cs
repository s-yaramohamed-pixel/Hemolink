using HemoLink.Data;
using HemoLink.Endpoints;
using HemoLink.Middleware;
using Microsoft.AspNetCore.Authentication.Cookies;

var b = WebApplication.CreateBuilder(args);
b.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = 401; return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = 403; return Task.CompletedTask; };
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
});
b.Services.AddAuthorization();
b.WebHost.UseUrls("http://localhost:5080");
var app = b.Build();

Db.ConnectionString = DatabaseBootstrap.Ensure(
    app.Configuration.GetConnectionString("Db")!,
    Path.Combine(app.Environment.ContentRootPath, "schema.sql"));

app.Lifetime.ApplicationStarted.Register(() =>
{
    try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("http://localhost:5080") { UseShellExecute = true }); }
    catch { Console.WriteLine("Open http://localhost:5080 in your browser."); }
});

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseDonorAccessRules();

var api = app.MapGroup("/api");
AuthEndpoints.Map(api);
AdminEndpoints.Map(api);
ReportEndpoints.Map(api);
InventoryEndpoints.Map(api);
DonorEndpoints.Map(api);
PortalEndpoints.Map(api);
RequisitionEndpoints.Map(api);
LogisticsEndpoints.Map(api);
AppointmentEndpoints.Map(api);
NetworkEndpoints.Map(api);

app.Run();
