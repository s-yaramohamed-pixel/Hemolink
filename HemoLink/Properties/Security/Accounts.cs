using System.Security.Cryptography;
using static HemoLink.Data.Db;

namespace HemoLink.Security;

public static class Accounts
{
    public static byte[] Hash(string pw, byte[] salt) => Rfc2898DeriveBytes.Pbkdf2(pw, salt, 100000, HashAlgorithmName.SHA256, 64);
    public static int CreateUser(string u, string pw, string name, string role, int? center, int? hospital, int? physician)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        return (int)S("INSERT App_User(Username,Password_Hash,Salt,Full_Name,Role,Center_ID,Hospital_ID,Physician_ID) OUTPUT INSERTED.User_ID VALUES(@u,@h,@s,@n,@r,@c,@hh,@p)",
            ("@u", u), ("@h", Hash(pw, salt)), ("@s", salt), ("@n", name), ("@r", role), ("@c", center), ("@hh", hospital), ("@p", physician))!;
    }
}
