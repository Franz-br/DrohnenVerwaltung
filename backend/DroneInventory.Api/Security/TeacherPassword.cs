using System.Security.Cryptography;
using System.Text;

namespace DroneInventory.Api.Security;

// shortcut: all teachers share one password, add user accounts when it matters who did what.
public class TeacherPassword(IConfiguration configuration)
{
    public const string Setting = "Auth:Password";

    // Without a password the API must not start, otherwise it would silently be open or unusable.
    public void EnsureConfigured()
    {
        if (string.IsNullOrWhiteSpace(configuration[Setting]))
        {
            throw new InvalidOperationException(
                "No password is configured. Set the environment variable Auth__Password.");
        }
    }

    // Comparing hashes in constant time reveals neither the length nor a matching prefix.
    public bool Matches(string? candidate) =>
        CryptographicOperations.FixedTimeEquals(Hash(candidate), Hash(configuration[Setting]));

    private static byte[] Hash(string? text) => SHA256.HashData(Encoding.UTF8.GetBytes(text ?? ""));
}
