using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

/// <summary>
/// Persists email/password in <see cref="PlayerPrefs"/> encrypted with AES-256-CBC using a key derived from
/// this app + device. This is obfuscation (not a banking-grade secret): rooted devices or backups can still be attacked.
/// Prefer platform keychains if you need stronger guarantees.
/// </summary>
public static class CredentialPrefsVault
{
    private const string KeyEmail = "ToonRush_CredVault_E";
    private const string KeyPassword = "ToonRush_CredVault_P";
    private const int IvByteCount = 16;

    public static bool HasStoredCredentials()
    {
        return !string.IsNullOrEmpty(PlayerPrefs.GetString(KeyEmail, string.Empty))
               && !string.IsNullOrEmpty(PlayerPrefs.GetString(KeyPassword, string.Empty));
    }

    /// <summary>Returns false if missing, corrupt, or decrypt fails.</summary>
    public static bool TryLoadCredentials(out string normalizedEmail, out string password)
    {
        normalizedEmail = string.Empty;
        password = string.Empty;

        string b64Email = PlayerPrefs.GetString(KeyEmail, string.Empty);
        string b64Pass = PlayerPrefs.GetString(KeyPassword, string.Empty);

        if (string.IsNullOrWhiteSpace(b64Email) || string.IsNullOrWhiteSpace(b64Pass))
        {
            return false;
        }

        try
        {
            normalizedEmail = DecryptUtf8FromBase64(b64Email);
            password = DecryptUtf8FromBase64(b64Pass);
            return !string.IsNullOrWhiteSpace(normalizedEmail) && !string.IsNullOrEmpty(password);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[CredentialPrefsVault] Could not decrypt stored credentials — clearing. " + e.Message);
            Clear();
            return false;
        }
    }

    public static void TrySaveCredentials(string normalizedEmail, string passwordPlain)
    {
        if (string.IsNullOrWhiteSpace(normalizedEmail) || string.IsNullOrEmpty(passwordPlain))
        {
            return;
        }

        try
        {
            PlayerPrefs.SetString(KeyEmail, EncryptUtf8ToBase64(normalizedEmail.Trim().ToLowerInvariant()));
            PlayerPrefs.SetString(KeyPassword, EncryptUtf8ToBase64(passwordPlain));
            PlayerPrefs.Save();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[CredentialPrefsVault] Save failed: " + e.Message);
        }
    }

    public static void Clear()
    {
        PlayerPrefs.DeleteKey(KeyEmail);
        PlayerPrefs.DeleteKey(KeyPassword);
        PlayerPrefs.Save();
    }

    private static byte[] BuildKey32Bytes()
    {
        string deviceSeed = !string.IsNullOrEmpty(SystemInfo.deviceUniqueIdentifier)
            ? SystemInfo.deviceUniqueIdentifier
            : ("fb:" + Application.persistentDataPath.GetHashCode());

        string seed = Application.identifier + "|" + deviceSeed + "|ToonRush.CredentialVault.v1";
        using SHA256 sha = SHA256.Create();
        return sha.ComputeHash(Encoding.UTF8.GetBytes(seed));
    }

    private static string EncryptUtf8ToBase64(string plaintext)
    {
        byte[] plainBytes = Encoding.UTF8.GetBytes(plaintext);
        using Aes aes = Aes.Create();
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.Key = BuildKey32Bytes();
        aes.GenerateIV();
        using ICryptoTransform enc = aes.CreateEncryptor();
        byte[] cipherBytes = enc.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
        byte[] payload = new byte[IvByteCount + cipherBytes.Length];
        Buffer.BlockCopy(aes.IV, 0, payload, 0, IvByteCount);
        Buffer.BlockCopy(cipherBytes, 0, payload, IvByteCount, cipherBytes.Length);
        return Convert.ToBase64String(payload);
    }

    private static string DecryptUtf8FromBase64(string base64Payload)
    {
        byte[] payload = Convert.FromBase64String(base64Payload);
        if (payload.Length <= IvByteCount)
        {
            throw new CryptographicException("Truncated payload.");
        }

        byte[] iv = new byte[IvByteCount];
        Buffer.BlockCopy(payload, 0, iv, 0, IvByteCount);
        int cipherLen = payload.Length - IvByteCount;
        byte[] cipher = new byte[cipherLen];
        Buffer.BlockCopy(payload, IvByteCount, cipher, 0, cipherLen);

        using Aes aes = Aes.Create();
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.Key = BuildKey32Bytes();
        aes.IV = iv;
        using ICryptoTransform dec = aes.CreateDecryptor();
        byte[] plainBytes = dec.TransformFinalBlock(cipher, 0, cipher.Length);
        return Encoding.UTF8.GetString(plainBytes);
    }
}
