namespace EnterpriseDeveloperPortal.Application.Common.Interfaces;

/// <summary>
/// Encrypts and decrypts sensitive strings (passwords, client secrets).
/// Implementations use ASP.NET Core Data Protection so that the key ring is
/// managed and rotated automatically by the platform.
/// </summary>
public interface IEncryptionService
{
    /// <summary>Returns an encrypted representation of <paramref name="plaintext"/>.</summary>
    string Encrypt(string plaintext);

    /// <summary>
    /// Decrypts a value previously produced by <see cref="Encrypt"/>.
    /// Returns <see langword="null"/> if the ciphertext is invalid or the key has been rotated.
    /// </summary>
    string? TryDecrypt(string ciphertext);
}
