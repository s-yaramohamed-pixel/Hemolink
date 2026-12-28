namespace HemoLink.Middleware;

public static class DonorAccessMiddleware
{
    public static void UseDonorAccessRules(this IApplicationBuilder app)
    {
        app.Use(async (c, n) =>
        {
            var path = c.Request.Path.Value ?? "";
            var allowed = new[] { "/api/me", "/api/lookups", "/api/donor/", "/api/rewards", "/api/vouchers", "/api/alerts/active", "/api/appointments", "/api/slots", "/api/map", "/api/password", "/api/logout", "/api/login" };
            if (c.User.IsInRole("Donor") && path.StartsWith("/api/") && !allowed.Any(x => path.StartsWith(x)))
            {
                c.Response.StatusCode = 403;
                return;
            }
            await n();
        });
    }
}
