using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;

namespace CorelMate.Core;

[DataContract]
public sealed class SavedFieldOverride
{
    [DataMember(EmitDefaultValue = false)] public int ShapeStaticId { get; set; }
    [DataMember(EmitDefaultValue = false)] public int InlineLineStart { get; set; }
    [DataMember(EmitDefaultValue = false)] public string OriginalTextHint { get; set; } = string.Empty;
    [DataMember(EmitDefaultValue = false)] public string ShapeNameHint { get; set; } = string.Empty;
    [DataMember(EmitDefaultValue = false)] public int Role { get; set; }
    [DataMember(EmitDefaultValue = false)] public string Key { get; set; } = string.Empty;
    [DataMember(EmitDefaultValue = false)] public string Placeholder { get; set; } = string.Empty;
    [DataMember(EmitDefaultValue = false)] public string Label { get; set; } = string.Empty;
    [DataMember(EmitDefaultValue = false)] public string ValueType { get; set; } = "text";
    [DataMember(EmitDefaultValue = false)] public string PairingMode { get; set; } = "manual_selection";
    [DataMember(EmitDefaultValue = false)] public bool IsInlineKeyValuePart { get; set; }
    [DataMember(EmitDefaultValue = false)] public string PrefixText { get; set; } = string.Empty;
    [DataMember(EmitDefaultValue = false)] public string PrefixFont { get; set; } = string.Empty;
    [DataMember(EmitDefaultValue = false)] public double PrefixSizePt { get; set; }
    [DataMember(EmitDefaultValue = false)] public string SuffixText { get; set; } = string.Empty;
    [DataMember(EmitDefaultValue = false)] public string SuffixFont { get; set; } = string.Empty;
    [DataMember(EmitDefaultValue = false)] public double SuffixSizePt { get; set; }
    [DataMember(EmitDefaultValue = false)] public string SampleValue { get; set; } = string.Empty;
    [DataMember(EmitDefaultValue = false)] public string Alignment { get; set; } = "left";
    [DataMember(EmitDefaultValue = false)] public string Font { get; set; } = string.Empty;
    [DataMember(EmitDefaultValue = false)] public double SizePt { get; set; }
    [DataMember(EmitDefaultValue = false)] public string ColorHex { get; set; } = "#000000";
    [DataMember(EmitDefaultValue = false)] public double XMm { get; set; }
    [DataMember(EmitDefaultValue = false)] public double YMm { get; set; }
    [DataMember(EmitDefaultValue = false)] public double WidthMm { get; set; }
    [DataMember(EmitDefaultValue = false)] public double HeightMm { get; set; }
}

[DataContract]
public sealed class SavedPageTemplateConfig
{
    [DataMember(EmitDefaultValue = false)] public int PageIndex { get; set; } = 1;
    [DataMember(EmitDefaultValue = false)] public List<SavedFieldOverride> FieldOverrides { get; set; } = new List<SavedFieldOverride>();
    [DataMember(EmitDefaultValue = false)] public Dictionary<string, string> ColumnMappings { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    [DataMember(EmitDefaultValue = false)] public string DataPath { get; set; } = string.Empty;
    [DataMember(EmitDefaultValue = false)] public string PhotosDir { get; set; } = string.Empty;
    [DataMember(EmitDefaultValue = false)] public string PhotoScale { get; set; } = "fill";
    [DataMember(EmitDefaultValue = false)] public string CdrVersion { get; set; } = "0";
    [DataMember(EmitDefaultValue = false)] public string TextAlignOverride { get; set; } = string.Empty;
    [DataMember(EmitDefaultValue = false)] public string ExportOutputFolder { get; set; } = string.Empty;
    [DataMember(EmitDefaultValue = false)] public string MergeOutputFolder { get; set; } = string.Empty;
    [DataMember(EmitDefaultValue = false)] public bool? AutoHindiFontMap { get; set; }
}

[DataContract]
public sealed class SavedDesignConfig
{
    [DataMember(EmitDefaultValue = false)] public string DesignKey { get; set; } = string.Empty;
    [DataMember(EmitDefaultValue = false)] public string DocumentName { get; set; } = string.Empty;
    [DataMember(EmitDefaultValue = false)] public string UpdatedUtc { get; set; } = string.Empty;
    [DataMember(EmitDefaultValue = false)] public Dictionary<string, SavedPageTemplateConfig> Pages { get; set; } = new Dictionary<string, SavedPageTemplateConfig>(StringComparer.Ordinal);
}

/// <summary>
/// Persists each CorelDRAW template design's field definitions, Prefix/Suffix, alignments,
/// Excel/CSV path, column mappings, and merge options across sessions.
/// </summary>
public static class TemplateDesignConfigStore
{
    public static string GetDefaultStoreDirectory() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CorelMate",
        "design-configs");

    public static string BuildDesignKey(string? fullFilePath, string? docName, double widthMm, double heightMm)
    {
        var path = (fullFilePath ?? string.Empty).Trim();
        if (!string.IsNullOrEmpty(path))
        {
            return "path:" + path.ToLowerInvariant();
        }

        var name = (docName ?? string.Empty).Trim();
        return string.Format(
            CultureInfo.InvariantCulture,
            "doc:{0}|{1:0.#}x{2:0.#}",
            name.ToLowerInvariant(),
            widthMm,
            heightMm);
    }

    public static string GetConfigFilePath(string designKey, string? baseDirectory = null)
    {
        var dir = string.IsNullOrWhiteSpace(baseDirectory) ? GetDefaultStoreDirectory() : baseDirectory!;
        using var sha = SHA256.Create();
        var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(designKey ?? string.Empty));
        var sb = new StringBuilder(24);
        for (var i = 0; i < 12; i++)
        {
            sb.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
        }
        return Path.Combine(dir, sb + ".json");
    }

    public static SavedDesignConfig? Load(string designKey, string? baseDirectory = null)
    {
        if (string.IsNullOrWhiteSpace(designKey)) return null;
        var path = GetConfigFilePath(designKey, baseDirectory);
        if (!File.Exists(path)) return null;

        try
        {
            var serializer = new DataContractJsonSerializer(typeof(SavedDesignConfig), new DataContractJsonSerializerSettings
            {
                UseSimpleDictionaryFormat = true
            });
            using var fs = File.OpenRead(path);
            return serializer.ReadObject(fs) as SavedDesignConfig;
        }
        catch
        {
            return null;
        }
    }

    public static bool Save(SavedDesignConfig config, string? baseDirectory = null)
    {
        if (config == null || string.IsNullOrWhiteSpace(config.DesignKey)) return false;
        try
        {
            var dir = string.IsNullOrWhiteSpace(baseDirectory) ? GetDefaultStoreDirectory() : baseDirectory!;
            Directory.CreateDirectory(dir);
            config.UpdatedUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);

            var path = GetConfigFilePath(config.DesignKey, dir);
            var tmp = path + ".tmp";
            var serializer = new DataContractJsonSerializer(typeof(SavedDesignConfig), new DataContractJsonSerializerSettings
            {
                UseSimpleDictionaryFormat = true
            });
            using (var ms = new MemoryStream())
            {
                serializer.WriteObject(ms, config);
                File.WriteAllBytes(tmp, ms.ToArray());
            }

            if (File.Exists(path))
            {
                File.Replace(tmp, path, null);
            }
            else
            {
                File.Move(tmp, path);
            }
            return true;
        }
        catch
        {
            return false;
        }
    }
}
