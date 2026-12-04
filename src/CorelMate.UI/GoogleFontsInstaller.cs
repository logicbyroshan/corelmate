using System;
using System.Collections.Generic;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CorelMate.Core;
using Microsoft.Win32;

namespace CorelMate.UI;

internal sealed class FontInstallOutcome
{
    public string RequestedFontName { get; set; } = string.Empty;
    public string ResolvedFamilyName { get; set; } = string.Empty;
    public bool Installed { get; set; }
    public string Source { get; set; } = string.Empty; // "Already Installed", "Google Fonts", "Local Folder", "Unavailable"
    public int FilesInstalled { get; set; }
    public string Message { get; set; } = string.Empty;
}

internal static class GoogleFontsInstaller
{
    private const string GoogleMetadataUrl = "https://fonts.google.com/metadata/fonts";
    private const uint WmFontChange = 0x001D;
    private const uint SmtoAbortIfHung = 0x0002;
    private static readonly IntPtr HwndBroadcast = new IntPtr(0xFFFF);

    private static readonly HttpClient SharedHttp = CreateHttpClient();
    private static readonly object CatalogLock = new object();
    private static HashSet<string>? _cachedGoogleCatalogFamilies;

    private static readonly Regex GdiStandardFaceSuffixRegex = new Regex(
        "[\\s_-]+(?:Regular|Normal|Roman|Book|Bold\\s+Italic|BoldItalic|Bold|Italic|Oblique)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int AddFontResourceW(string lpszFilename);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(
        IntPtr hWnd,
        uint msg,
        IntPtr wParam,
        IntPtr lParam,
        uint fuFlags,
        uint uTimeout,
        out IntPtr lpdwResult);

    public static HashSet<string> GetInstalledFontFamilySet()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var collection = new InstalledFontCollection();
            foreach (var family in collection.Families)
            {
                if (!string.IsNullOrWhiteSpace(family.Name))
                {
                    set.Add(family.Name.Trim());
                }
            }
        }
        catch
        {
        }

        return set;
    }

    public static bool IsFontInstalled(string rawFontName, HashSet<string> installedFamilies)
    {
        if (string.IsNullOrWhiteSpace(rawFontName) || installedFamilies.Count == 0)
        {
            return false;
        }

        var trimmed = rawFontName.Trim();
        if (installedFamilies.Contains(trimmed))
        {
            return true;
        }

        var spaceNormalized = Regex.Replace(trimmed, "[_-]+", " ").Trim();
        if (installedFamilies.Contains(spaceNormalized))
        {
            return true;
        }

        // Standard GDI face suffixes (Regular, Bold, Italic) share the base family name in InstalledFontCollection.
        var gdiBase = GdiStandardFaceSuffixRegex.Replace(spaceNormalized, string.Empty).Trim();
        if (!string.IsNullOrEmpty(gdiBase) && installedFamilies.Contains(gdiBase))
        {
            return true;
        }

        return false;
    }

    public static async Task<List<FontInstallOutcome>> InstallMissingFontsAsync(
        IEnumerable<string> missingFontNames,
        string? localFontsFolder,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

        var outcomes = new List<FontInstallOutcome>();
        var distinctRequests = new List<string>();
        var seenReq = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in missingFontNames)
        {
            var trimmed = (raw ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(trimmed) && seenReq.Add(trimmed))
            {
                distinctRequests.Add(trimmed);
            }
        }

        if (distinctRequests.Count == 0)
        {
            return outcomes;
        }

        var installedSet = GetInstalledFontFamilySet();
        var googleCatalog = await TryLoadGoogleCatalogAsync(progress, cancellationToken).ConfigureAwait(false);
        var downloadedFamilies = new Dictionary<string, FontInstallOutcome>(StringComparer.OrdinalIgnoreCase);
        var anyGdiChange = false;

        foreach (var requested in distinctRequests)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (IsFontInstalled(requested, installedSet))
            {
                outcomes.Add(new FontInstallOutcome
                {
                    RequestedFontName = requested,
                    ResolvedFamilyName = requested,
                    Installed = true,
                    Source = "Already Installed",
                    Message = "Already installed on Windows."
                });
                continue;
            }

            // 1. Check optional local fonts backup folder first
            if (!string.IsNullOrWhiteSpace(localFontsFolder) && Directory.Exists(localFontsFolder))
            {
                var localFiles = FindMatchingLocalFontFiles(requested, localFontsFolder!);
                if (localFiles.Count > 0)
                {
                    progress?.Report($"Installing '{requested}' from local folder...");
                    var count = 0;
                    var resolved = requested;
                    foreach (var localPath in localFiles)
                    {
                        if (InstallLocalOrDownloadedFontFile(localPath, out var famName, out _))
                        {
                            count++;
                            if (!string.IsNullOrWhiteSpace(famName)) resolved = famName;
                            anyGdiChange = true;
                        }
                    }

                    if (count > 0)
                    {
                        installedSet = GetInstalledFontFamilySet();
                        outcomes.Add(new FontInstallOutcome
                        {
                            RequestedFontName = requested,
                            ResolvedFamilyName = resolved,
                            Installed = true,
                            Source = "Local Folder",
                            FilesInstalled = count,
                            Message = $"Installed {count} font file(s) from local folder."
                        });
                        continue;
                    }
                }
            }

            // 2. Resolve via Google Fonts keyless public endpoints
            var candidates = CdrFontInspector.BuildGoogleFontQueryCandidates(requested);
            var matchedFamily = FindGoogleCatalogMatch(candidates, googleCatalog);

            if (matchedFamily != null && downloadedFamilies.TryGetValue(matchedFamily, out var cachedOutcome))
            {
                outcomes.Add(new FontInstallOutcome
                {
                    RequestedFontName = requested,
                    ResolvedFamilyName = cachedOutcome.ResolvedFamilyName,
                    Installed = cachedOutcome.Installed,
                    Source = cachedOutcome.Source,
                    FilesInstalled = cachedOutcome.FilesInstalled,
                    Message = cachedOutcome.Message
                });
                continue;
            }

            var familiesToTry = matchedFamily != null
                ? new List<string> { matchedFamily }
                : candidates;

            FontInstallOutcome? googleOutcome = null;
            foreach (var familyCandidate in familiesToTry)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (downloadedFamilies.TryGetValue(familyCandidate, out var prev))
                {
                    googleOutcome = prev;
                    break;
                }

                progress?.Report($"Checking Google Fonts for '{familyCandidate}'...");
                var fileRefs = await FetchGoogleFontFileRefsAsync(familyCandidate, cancellationToken).ConfigureAwait(false);
                if (fileRefs.Count == 0)
                {
                    continue;
                }

                progress?.Report($"Downloading '{familyCandidate}' ({fileRefs.Count} file(s))...");
                var installedCount = await DownloadAndInstallFontFilesAsync(
                    familyCandidate,
                    fileRefs,
                    progress,
                    cancellationToken).ConfigureAwait(false);

                if (installedCount > 0)
                {
                    anyGdiChange = true;
                    installedSet = GetInstalledFontFamilySet();
                    var created = new FontInstallOutcome
                    {
                        RequestedFontName = requested,
                        ResolvedFamilyName = familyCandidate,
                        Installed = true,
                        Source = "Google Fonts",
                        FilesInstalled = installedCount,
                        Message = $"Installed {installedCount} font file(s) for '{familyCandidate}'."
                    };
                    downloadedFamilies[familyCandidate] = created;
                    googleOutcome = created;
                    break;
                }
            }

            if (googleOutcome != null)
            {
                outcomes.Add(new FontInstallOutcome
                {
                    RequestedFontName = requested,
                    ResolvedFamilyName = googleOutcome.ResolvedFamilyName,
                    Installed = googleOutcome.Installed,
                    Source = googleOutcome.Source,
                    FilesInstalled = googleOutcome.FilesInstalled,
                    Message = googleOutcome.Message
                });
            }
            else
            {
                outcomes.Add(new FontInstallOutcome
                {
                    RequestedFontName = requested,
                    Installed = false,
                    Source = "Unavailable",
                    Message = "Not found on Google Fonts (proprietary or custom font). Use Local Font Folder or Curve on open."
                });
            }
        }

        if (anyGdiChange)
        {
            BroadcastFontChange();
        }

        return outcomes;
    }

    private static async Task<HashSet<string>?> TryLoadGoogleCatalogAsync(
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        lock (CatalogLock)
        {
            if (_cachedGoogleCatalogFamilies != null && _cachedGoogleCatalogFamilies.Count > 0)
            {
                return _cachedGoogleCatalogFamilies;
            }
        }

        try
        {
            progress?.Report("Loading Google Fonts catalog...");
            using var resp = await SharedHttp.GetAsync(GoogleMetadataUrl, cancellationToken).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return null;

            var text = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            var set = GoogleFontsCatalogParser.ParseMetadataCatalogFamilies(text);
            if (set.Count > 0)
            {
                lock (CatalogLock)
                {
                    _cachedGoogleCatalogFamilies = set;
                }
                return set;
            }
        }
        catch
        {
        }

        return null;
    }

    private static string? FindGoogleCatalogMatch(List<string> candidates, HashSet<string>? catalog)
    {
        if (catalog == null || catalog.Count == 0) return null;

        foreach (var candidate in candidates)
        {
            if (catalog.TryGetValue(candidate, out var actual))
            {
                return actual;
            }
        }

        return null;
    }

    private static async Task<List<GoogleFontFileRef>> FetchGoogleFontFileRefsAsync(
        string familyName,
        CancellationToken cancellationToken)
    {
        try
        {
            var downloadListUrl = "https://fonts.google.com/download/list?family=" + Uri.EscapeDataString(familyName);
            using var resp = await SharedHttp.GetAsync(downloadListUrl, cancellationToken).ConfigureAwait(false);
            if (resp.IsSuccessStatusCode)
            {
                var body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                var refs = GoogleFontsCatalogParser.ParseDownloadListJson(body);
                if (refs.Count > 0)
                {
                    return FilterPreferredFontFiles(refs);
                }
            }
        }
        catch
        {
        }

        // CSS2 fallback returns direct .ttf links when using default non-woff2 Accept header.
        string[] cssQueries =
        {
            $"https://fonts.googleapis.com/css2?family={Uri.EscapeDataString(familyName)}:wght@100;200;300;400;500;600;700;800;900",
            $"https://fonts.googleapis.com/css2?family={Uri.EscapeDataString(familyName)}"
        };

        foreach (var cssUrl in cssQueries)
        {
            try
            {
                using var cssResp = await SharedHttp.GetAsync(cssUrl, cancellationToken).ConfigureAwait(false);
                if (!cssResp.IsSuccessStatusCode) continue;

                var cssText = await cssResp.Content.ReadAsStringAsync().ConfigureAwait(false);
                var cssRefs = GoogleFontsCatalogParser.ParseCss2FontFaceUrls(cssText, familyName);
                if (cssRefs.Count > 0)
                {
                    return cssRefs;
                }
            }
            catch
            {
            }
        }

        return new List<GoogleFontFileRef>();
    }

    private static List<GoogleFontFileRef> FilterPreferredFontFiles(List<GoogleFontFileRef> refs)
    {
        // Prefer named static weights over axis variable filenames if both exist in manifest.
        var staticFiles = refs.Where(r => !r.FileName.Contains("[")).ToList();
        return staticFiles.Count > 0 ? staticFiles : refs;
    }

    private static async Task<int> DownloadAndInstallFontFilesAsync(
        string familyName,
        List<GoogleFontFileRef> fileRefs,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "CorelMate-Fonts", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        var installedCount = 0;
        try
        {
            for (var i = 0; i < fileRefs.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var fileRef = fileRefs[i];
                progress?.Report($"Installing {familyName} ({i + 1}/{fileRefs.Count})...");

                var bytes = await SharedHttp.GetByteArrayAsync(fileRef.Url).ConfigureAwait(false);
                if (!LooksLikeValidFontBinary(bytes))
                {
                    continue;
                }

                var tempFile = Path.Combine(tempDir, fileRef.FileName);
                File.WriteAllBytes(tempFile, bytes);

                if (InstallLocalOrDownloadedFontFile(tempFile, out _, out _))
                {
                    installedCount++;
                }
            }
        }
        finally
        {
            try
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
            catch
            {
            }
        }

        return installedCount;
    }

    private static bool InstallLocalOrDownloadedFontFile(
        string sourceFontPath,
        out string familyDisplayName,
        out string error)
    {
        familyDisplayName = Path.GetFileNameWithoutExtension(sourceFontPath);
        error = string.Empty;

        try
        {
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var userFontsDir = Path.Combine(localAppData, "Microsoft", "Windows", "Fonts");
            Directory.CreateDirectory(userFontsDir);

            var fileName = Path.GetFileName(sourceFontPath);
            var destPath = Path.Combine(userFontsDir, fileName);

            var readFamily = TryReadFontFaceDisplayName(sourceFontPath, out var regTitle);
            if (!string.IsNullOrWhiteSpace(readFamily))
            {
                familyDisplayName = readFamily;
            }

            if (!File.Exists(destPath))
            {
                File.Copy(sourceFontPath, destPath, overwrite: false);
            }
            else
            {
                var srcLen = new FileInfo(sourceFontPath).Length;
                var dstLen = new FileInfo(destPath).Length;
                if (srcLen != dstLen)
                {
                    try { File.Copy(sourceFontPath, destPath, overwrite: true); } catch { }
                }
            }

            using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows NT\CurrentVersion\Fonts");
            if (key != null)
            {
                var ext = Path.GetExtension(destPath);
                var suffix = string.Equals(ext, ".otf", StringComparison.OrdinalIgnoreCase)
                    ? " (OpenType)"
                    : " (TrueType)";
                var regValueName = regTitle + suffix;
                key.SetValue(regValueName, destPath, RegistryValueKind.String);
            }

            AddFontResourceW(destPath);
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    private static string TryReadFontFaceDisplayName(string fontFilePath, out string registryTitle)
    {
        var stem = Path.GetFileNameWithoutExtension(fontFilePath);
        registryTitle = stem;

        try
        {
            using var pfc = new PrivateFontCollection();
            pfc.AddFontFile(fontFilePath);
            if (pfc.Families.Length > 0 && !string.IsNullOrWhiteSpace(pfc.Families[0].Name))
            {
                var fam = pfc.Families[0].Name.Trim();
                // Distinguish weight files of the same family (e.g. Poppins-Bold.ttf -> "Poppins-Bold")
                // so registry values do not overwrite each other.
                registryTitle = string.Equals(stem, fam, StringComparison.OrdinalIgnoreCase)
                    ? fam
                    : $"{fam} - {stem}";
                return fam;
            }
        }
        catch
        {
        }

        return stem;
    }

    private static List<string> FindMatchingLocalFontFiles(string rawFontName, string localFolder)
    {
        var matches = new List<string>();
        var candidates = CdrFontInspector.BuildGoogleFontQueryCandidates(rawFontName);
        var normalizedCandidates = new HashSet<string>(
            candidates.Select(NormalizeTokenForMatch),
            StringComparer.OrdinalIgnoreCase);

        try
        {
            foreach (var file in EnumerateFontFilesSafe(localFolder))
            {
                var stemNorm = NormalizeTokenForMatch(Path.GetFileNameWithoutExtension(file));
                if (normalizedCandidates.Contains(stemNorm) ||
                    normalizedCandidates.Any(c => c.Length >= 3 && stemNorm.StartsWith(c, StringComparison.OrdinalIgnoreCase)))
                {
                    matches.Add(file);
                    continue;
                }

                var readFamily = TryReadFontFaceDisplayName(file, out _);
                var famNorm = NormalizeTokenForMatch(readFamily);
                if (normalizedCandidates.Contains(famNorm))
                {
                    matches.Add(file);
                }
            }
        }
        catch
        {
        }

        return matches;
    }

    private static IEnumerable<string> EnumerateFontFilesSafe(string root)
    {
        var queue = new Queue<string>();
        queue.Enqueue(root);
        var depthLimit = 0;

        while (queue.Count > 0 && depthLimit < 400)
        {
            depthLimit++;
            var dir = queue.Dequeue();

            string[] files;
            try { files = Directory.GetFiles(dir); } catch { continue; }

            foreach (var f in files)
            {
                if (f.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) ||
                    f.EndsWith(".otf", StringComparison.OrdinalIgnoreCase))
                {
                    yield return f;
                }
            }

            string[] subDirs;
            try { subDirs = Directory.GetDirectories(dir); } catch { continue; }
            foreach (var sub in subDirs)
            {
                queue.Enqueue(sub);
            }
        }
    }

    private static string NormalizeTokenForMatch(string? input)
        => string.IsNullOrWhiteSpace(input)
            ? string.Empty
            : Regex.Replace(input!, "[^A-Za-z0-9]+", string.Empty).Trim();

    private static bool LooksLikeValidFontBinary(byte[] bytes)
    {
        if (bytes == null || bytes.Length < 12) return false;
        // TrueType: 00 01 00 00 | 'true', OpenType CFF: 'OTTO', TrueType Collection: 'ttcf'
        if (bytes[0] == 0x00 && bytes[1] == 0x01 && bytes[2] == 0x00 && bytes[3] == 0x00) return true;
        if (bytes[0] == 'O' && bytes[1] == 'T' && bytes[2] == 'T' && bytes[3] == 'O') return true;
        if (bytes[0] == 't' && bytes[1] == 't' && bytes[2] == 'c' && bytes[3] == 'f') return true;
        if (bytes[0] == 't' && bytes[1] == 'r' && bytes[2] == 'u' && bytes[3] == 'e') return true;
        return false;
    }

    private static void BroadcastFontChange()
    {
        try
        {
            SendMessageTimeout(HwndBroadcast, WmFontChange, IntPtr.Zero, IntPtr.Zero, SmtoAbortIfHung, 1000, out _);
        }
        catch
        {
        }
    }

    private static HttpClient CreateHttpClient()
    {
        var handler = new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
        };

        var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(25)
        };
        client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "CorelMate/1.18 (Windows; TrueType)");
        return client;
    }
}
