using Microsoft.Data.SqlClient;

namespace HemoLink.Data;

public static class DatabaseBootstrap
{
    public static string Ensure(string configured, string schemaPath)
    {
        var first = new SqlConnectionStringBuilder(configured);
        var error = "";
        foreach (var server in new[] { first.DataSource, @".\SQLEXPRESS", @"(localdb)\MSSQLLocalDB" }.Distinct())
        {
            var target = new SqlConnectionStringBuilder(configured) { DataSource = server, ConnectTimeout = 8 };
            var master = new SqlConnectionStringBuilder(target.ConnectionString) { InitialCatalog = "master", Pooling = false };
            using var c = new SqlConnection(master.ConnectionString);
            try { c.Open(); }
            catch (SqlException ex) { error = ex.Message; continue; }
            void Run(string sql) { using var m = new SqlCommand(sql, c); m.ExecuteNonQuery(); }
            using var check = new SqlCommand("SELECT DB_ID('HemoLinkApp')", c);
            if (check.ExecuteScalar() == DBNull.Value)
            {
                Console.WriteLine($"Creating the database on {server} ...");
                var batches = System.Text.RegularExpressions.Regex.Split(File.ReadAllText(schemaPath), @"^\s*GO\s*$", System.Text.RegularExpressions.RegexOptions.Multiline);
                try
                {
                    foreach (var sql in batches.Skip(1)) if (!string.IsNullOrWhiteSpace(sql)) Run(sql);
                }
                catch
                {
                    Run("USE master; DROP DATABASE IF EXISTS HemoLinkApp;");
                    throw;
                }
            }
            Console.WriteLine($"Connected to SQL Server: {server}");
            return target.ConnectionString;
        }
        throw new InvalidOperationException("No SQL Server found. Install SQL Server Express, then run again. Details: " + error);
    }
}
