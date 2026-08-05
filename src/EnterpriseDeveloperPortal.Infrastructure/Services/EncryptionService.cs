using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using Microsoft.AspNetCore.DataProtection;

namespace EnterpriseDeveloperPortal.Infrastructure.Services;

/// <summary>
/// Encrypts and decrypts sensitive strings using the ASP.NET Core Data Protection API.
/// The key ring is managed by the platform (persisted to disk via <c>PersistKeysToFileSystem</c>
/// configured in <c>Program.cs</c>) and is rotated automatically.
/// </summary>
public sealed class EncryptionService : IEncryptionService
{
    private readonly IDataProtector _protector;

    public EncryptionService(IDataProtectionProvider provider)
        => _protector = provider.CreateProtector("EnterpriseDeveloperPortal.ProjectSecrets.v1");

    /// <inheritdoc />
    public string Encrypt(string plaintext) => _protector.Protect(plaintext);

    /// <inheritdoc />
    public string? TryDecrypt(string ciphertext)
    {
        try   { return _protector.Unprotect(ciphertext); }
        catch { return null; }
    }
}
