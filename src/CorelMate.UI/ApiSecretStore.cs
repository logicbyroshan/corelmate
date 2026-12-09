using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace CorelMate.UI;

/// <summary>
/// Encrypts and persists per-user API keys using Windows DPAPI (CurrentUser scope)
/// and transparently migrates any legacy plaintext key files.
/// </summary>
internal static class ApiSecretStore
{
    public static string Protect(string? plainSecret, string purpose)
    {
        var clean = (plainSecret ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(clean)) return string.Empty;

        var data = Encoding.UTF8.GetBytes(clean);
        var entropy = Encoding.UTF8.GetBytes($"CorelMate.ApiSecret.v1:{purpose}");
        var cipher = ProtectedData.Protect(data, entropy, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(cipher);
    }

    public static string Unprotect(string? protectedBase64, string purpose)
    {
        var clean = (protectedBase64 ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(clean)) return string.Empty;

        try
        {
            var cipher = Convert.FromBase64String(clean);
            var entropy = Encoding.UTF8.GetBytes($"CorelMate.ApiSecret.v1:{purpose}");
            var data = ProtectedData.Unprotect(cipher, entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(data);
        }
        catch
        {
            return string.Empty;
        }
    }

    public static Dictionary<string, string> LoadConfigMap(
        string filePath,
        string secretPurpose,
        out string apiKey,
        out bool migratedLegacyPlaintextKey)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        apiKey = string.Empty;
        migratedLegacyPlaintextKey = false;

        try
        {
            if (!File.Exists(filePath)) return map;

            string? encKey = null;
            string? legacyKey = null;
            foreach (var rawLine in File.ReadAllLines(filePath, Encoding.UTF8))
            {
                var sep = rawLine.IndexOf('=');
                if (sep <= 0) continue;
                var k = rawLine.Substring(0, sep).Trim();
                var v = rawLine.Substring(sep + 1).Trim();
                if (string.Equals(k, "encKey", StringComparison.OrdinalIgnoreCase))
                {
                    encKey = v;
                }
                else if (string.Equals(k, "key", StringComparison.OrdinalIgnoreCase))
                {
                    legacyKey = v;
                }
                else if (k.Length > 0)
                {
                    map[k] = v;
                }
            }

            if (!string.IsNullOrEmpty(encKey))
            {
                apiKey = Unprotect(encKey, secretPurpose);
            }
            else if (!string.IsNullOrEmpty(legacyKey))
            {
                apiKey = legacyKey!;
                migratedLegacyPlaintextKey = true;
            }
        }
        catch
        {
        }

        return map;
    }

    public static void SaveConfigMap(
        string filePath,
        string secretPurpose,
        IReadOnlyDictionary<string, string> values,
        string? plainApiKey)
    {
        try
        {
            var dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir!);

            var sb = new StringBuilder();
            foreach (var kvp in values)
            {
                if (string.IsNullOrWhiteSpace(kvp.Key) ||
                    string.Equals(kvp.Key, "key", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(kvp.Key, "encKey", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var cleanVal = (kvp.Value ?? string.Empty).Replace("\r", string.Empty).Replace("\n", " ").Trim();
                sb.Append(kvp.Key.Trim()).Append('=').Append(cleanVal).Append('\n');
            }

            var protectedKey = Protect(plainApiKey, secretPurpose);
            if (!string.IsNullOrEmpty(protectedKey))
            {
                sb.Append("encKey=").Append(protectedKey).Append('\n');
            }

            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(false));
        }
        catch
        {
        }
    }
}
