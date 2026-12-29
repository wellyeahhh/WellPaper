using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace WellPaper.Services
{
    public sealed record UpdateInfo(
        string TagName,
        string DisplayVersion,
        Version NormalizedVersion,
        string ReleaseNotes,
        string HtmlUrl,
        string DownloadUrl,
        string AssetName);

    public readonly record struct DownloadProgressInfo(
        double Percentage,
        long BytesReceived,
        long? TotalBytes);

    public sealed record UpdateCheckResult(
        bool IsSuccess,
        bool IsUpdateAvailable,
        UpdateInfo? Update,
        string? ErrorMessage);

    public sealed class UpdateService
    {
        public const string LatestReleaseUrl = "https://api.github.com/repos/wellyeahhh/WellPaper/releases/latest";
        public static string DefaultReleaseNotes => LocalizationService.Get("Str_Update_DefaultNotes");
        public static string UpdateInstallerPath => Path.Combine(Path.GetTempPath(), "WellPaper_Update.exe");

        private static readonly HttpClient ApiHttp = CreateApiClient();
        private static readonly HttpClient DownloadHttp = CreateDownloadClient();

        private static HttpClient CreateApiClient()
        {
            var client = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(10)
            };
            client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("WellPaper-Updater", "1.0"));
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            return client;
        }

        private static HttpClient CreateDownloadClient()
        {
            var client = new HttpClient
            {
                Timeout = TimeSpan.FromMinutes(15)
            };
            client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("WellPaper-Updater", "1.0"));
            return client;
        }

        public static Version GetCurrentVersion()
        {
            Version? v = Assembly.GetExecutingAssembly().GetName().Version;
            if (v == null)
            {
                return new Version(1, 2, 1);
            }

            return new Version(
                Math.Max(0, v.Major),
                Math.Max(0, v.Minor),
                Math.Max(0, v.Build));
        }

        public static string GetCurrentVersionDisplay()
        {
            Version v = GetCurrentVersion();
            return $"v{v.Major}.{v.Minor}.{v.Build}";
        }

        public static bool TryParseNormalizedVersion(string? raw, out Version normalized)
        {
            normalized = new Version(0, 0, 0);
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }

            string cleaned = raw.Trim();
            if (cleaned.StartsWith('v') || cleaned.StartsWith('V'))
            {
                cleaned = cleaned.Substring(1).Trim();
            }

            int suffixIndex = cleaned.IndexOfAny(new[] { '-', '+' });
            if (suffixIndex >= 0)
            {
                cleaned = cleaned.Substring(0, suffixIndex).Trim();
            }

            if (string.IsNullOrEmpty(cleaned))
            {
                return false;
            }

            string[] parts = cleaned.Split('.', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0 || !int.TryParse(parts[0], out int major) || major < 0)
            {
                return false;
            }

            int minor = 0;
            if (parts.Length >= 2)
            {
                if (!int.TryParse(parts[1], out minor) || minor < 0)
                {
                    return false;
                }
            }

            int build = 0;
            if (parts.Length >= 3)
            {
                if (!int.TryParse(parts[2], out build) || build < 0)
                {
                    return false;
                }
            }

            normalized = new Version(major, minor, build);
            return true;
        }

        public async Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken ct = default)
        {
            try
            {
                using HttpResponseMessage response = await ApiHttp.GetAsync(LatestReleaseUrl, ct);
                if (!response.IsSuccessStatusCode)
                {
                    return new UpdateCheckResult(false, false, null, $"HTTP {(int)response.StatusCode}");
                }

                await using Stream stream = await response.Content.ReadAsStreamAsync(ct);
                using JsonDocument doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
                JsonElement root = doc.RootElement;

                string tagName = GetStringProperty(root, "tag_name");
                if (!TryParseNormalizedVersion(tagName, out Version remoteVersion))
                {
                    return new UpdateCheckResult(true, false, null, null);
                }

                string body = GetStringProperty(root, "body");
                string htmlUrl = GetStringProperty(root, "html_url");

                string? downloadUrl = null;
                string? assetName = null;

                if (root.TryGetProperty("assets", out JsonElement assets) && assets.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement asset in assets.EnumerateArray())
                    {
                        string name = GetStringProperty(asset, "name");
                        string url = GetStringProperty(asset, "browser_download_url");

                        if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                            && Uri.TryCreate(url, UriKind.Absolute, out Uri? parsedUri)
                            && (parsedUri.Scheme == Uri.UriSchemeHttp || parsedUri.Scheme == Uri.UriSchemeHttps))
                        {
                            downloadUrl = url;
                            assetName = name;
                            break;
                        }
                    }
                }

                Version currentVersion = GetCurrentVersion();
                if (remoteVersion > currentVersion && !string.IsNullOrWhiteSpace(downloadUrl) && !string.IsNullOrWhiteSpace(assetName))
                {
                    string displayVersion = tagName.Trim();
                    if (displayVersion.StartsWith('v') || displayVersion.StartsWith('V'))
                    {
                        displayVersion = displayVersion.Substring(1).Trim();
                    }

                    if (string.IsNullOrWhiteSpace(displayVersion))
                    {
                        displayVersion = remoteVersion.ToString();
                    }

                    string notes = string.IsNullOrWhiteSpace(body) ? DefaultReleaseNotes : body.Trim();
                    var info = new UpdateInfo(
                        TagName: tagName,
                        DisplayVersion: displayVersion,
                        NormalizedVersion: remoteVersion,
                        ReleaseNotes: notes,
                        HtmlUrl: htmlUrl,
                        DownloadUrl: downloadUrl,
                        AssetName: assetName);

                    return new UpdateCheckResult(true, true, info, null);
                }

                return new UpdateCheckResult(true, false, null, null);
            }
            catch (Exception ex)
            {
                return new UpdateCheckResult(false, false, null, ex.Message);
            }
        }

        public async Task<string> DownloadUpdateAsync(
            UpdateInfo update,
            IProgress<DownloadProgressInfo>? progress,
            CancellationToken ct = default)
        {
            string targetPath = UpdateInstallerPath;
            string partPath = targetPath + ".part";

            try
            {
                using HttpResponseMessage response = await DownloadHttp.GetAsync(
                    update.DownloadUrl,
                    HttpCompletionOption.ResponseHeadersRead,
                    ct);
                response.EnsureSuccessStatusCode();

                long? totalBytes = response.Content.Headers.ContentLength;
                long totalRead = 0;
                long lastReportTick = 0;

                await using (Stream remoteStream = await response.Content.ReadAsStreamAsync(ct))
                await using (var localStream = new FileStream(partPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    var buffer = new byte[81920];
                    int read;
                    while ((read = await remoteStream.ReadAsync(buffer, ct)) > 0)
                    {
                        await localStream.WriteAsync(buffer.AsMemory(0, read), ct);
                        totalRead += read;

                        long nowTick = Environment.TickCount64;
                        if (nowTick - lastReportTick >= 60)
                        {
                            lastReportTick = nowTick;
                            double pct = totalBytes.HasValue && totalBytes.Value > 0
                                ? Math.Clamp((double)totalRead / totalBytes.Value * 100.0, 0.0, 100.0)
                                : 0.0;
                            progress?.Report(new DownloadProgressInfo(pct, totalRead, totalBytes));
                        }
                    }
                }

                var partInfo = new FileInfo(partPath);
                if (!partInfo.Exists || partInfo.Length == 0)
                {
                    throw new IOException(LocalizationService.Get("Str_Update_ErrEmpty"));
                }

                File.Move(partPath, targetPath, overwrite: true);

                var targetInfo = new FileInfo(targetPath);
                if (!targetInfo.Exists || targetInfo.Length == 0)
                {
                    throw new IOException(LocalizationService.Get("Str_Update_ErrSave"));
                }

                progress?.Report(new DownloadProgressInfo(100.0, totalRead, totalBytes ?? totalRead));
                return targetPath;
            }
            catch
            {
                TryDeleteFile(partPath);
                throw;
            }
        }

        private static string GetStringProperty(JsonElement element, string propertyName)
        {
            if (element.TryGetProperty(propertyName, out JsonElement prop) && prop.ValueKind == JsonValueKind.String)
            {
                return prop.GetString() ?? string.Empty;
            }

            return string.Empty;
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
                // Ignore cleanup IO errors.
            }
        }
    }
}
