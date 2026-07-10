using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging;

namespace WpAiContentStudio.Services;

public interface ISiteEncryptionService
{
    byte[] Encrypt(string plaintext);
    string Decrypt(byte[] ciphertext);
    bool TryDecrypt(byte[] ciphertext, out string? plaintext);
}

public class SiteEncryptionService : ISiteEncryptionService
{
    private readonly IDataProtector _protector;
    private readonly ILogger<SiteEncryptionService> _logger;

    public SiteEncryptionService(IDataProtectionProvider provider, ILogger<SiteEncryptionService> logger)
    {
        _protector = provider.CreateProtector("SiteAppPassword");
        _logger = logger;
    }

    public byte[] Encrypt(string plaintext)
    {
        var protectedString = _protector.Protect(plaintext);
        return Encoding.UTF8.GetBytes(protectedString);
    }

    public string Decrypt(byte[] ciphertext)
    {
        if (TryDecrypt(ciphertext, out var plaintext) && plaintext != null)
        {
            return plaintext;
        }

        throw new CryptographicException("Failed to decrypt ciphertext: invalid payload or missing key.");
    }

    public bool TryDecrypt(byte[] ciphertext, out string? plaintext)
    {
        plaintext = null;

        if (ciphertext == null || ciphertext.Length == 0)
        {
            _logger.LogWarning("Attempted to decrypt an empty site app password payload.");
            return false;
        }

        try
        {
            var protectedString = Encoding.UTF8.GetString(ciphertext);
            plaintext = _protector.Unprotect(protectedString);
            return true;
        }
        catch (CryptographicException ex)
        {
            _logger.LogWarning(ex, "Failed to decrypt site app password due to invalid payload.");
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while decrypting site app password.");
            return false;
        }
    }
}
