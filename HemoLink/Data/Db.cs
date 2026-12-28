using Microsoft.Data.SqlClient;

namespace HemoLink.Data;

public static class Db
{
    public static string ConnectionString { get; set; } = "";

    public static List<Dictionary<string, object?>> Q(string sql, params (string, object?)[] p)
    {
        using var c = new SqlConnection(ConnectionString);
        c.Open();
        using var m = new SqlCommand(sql, c);
        foreach (var (k, v) in p) m.Parameters.AddWithValue(k, v ?? DBNull.Value);
        using var r = m.ExecuteReader();
        var l = new List<Dictionary<string, object?>>();
        while (r.Read())
        {
            var d = new Dictionary<string, object?>();
            for (var i = 0; i < r.FieldCount; i++) d[r.GetName(i)] = r.IsDBNull(i) ? null : r.GetValue(i);
            l.Add(d);
        }
        return l;
    }
    public static object? S(string sql, params (string, object?)[] p)
    {
        using var c = new SqlConnection(ConnectionString);
        c.Open();
        using var m = new SqlCommand(sql, c);
        foreach (var (k, v) in p) m.Parameters.AddWithValue(k, v ?? DBNull.Value);
        var o = m.ExecuteScalar();
        return o == DBNull.Value ? null : o;
    }
}
