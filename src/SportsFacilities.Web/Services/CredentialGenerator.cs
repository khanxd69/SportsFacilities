using System.Security.Cryptography;

namespace SportsFacilities.Web.Services;

// Generates the system credential handed to a customer after registration (Dev-Docs §6A.1:
// "the system sends the user's login credentials through the registered email address" —
// customers never choose their own password at signup).
public static class CredentialGenerator
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789";

    public static string GeneratePassword(int length = 12)
    {
        var chars = new char[length];
        for (var i = 0; i < length; i++)
        {
            chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        }
        return new string(chars);
    }
}
