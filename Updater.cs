using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO.Compression;

namespace RobinColor {
internal sealed class ReleaseInfo {
    internal string TagName = "";
    internal string VersionText = "";
    internal Version ParsedVersion;
    internal string HtmlUrl = "";
    internal string AssetUrl = "";
    internal string AssetName = "";
    internal string Notes = "";
}

internal static class Updater {
    internal const string Repo = "1164origami/EasyColor";
    internal const string ExpectedAsset = "EasyColor.zip";
    const string ApiUrl = "https://api.github.com/repos/" + Repo + "/releases/latest";
    internal const string ReleasesPage = "https://github.com/" + Repo + "/releases/latest";

    static Updater() {
        try {
            // Enable TLS 1.2 (3072) and TLS 1.3 (12288) on .NET Framework 4.x for GitHub HTTPS.
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
        } catch {}
    }

    internal static bool IsAllowedGitHubUrl(string url) {
        Uri uri;
        if(string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out uri)) return false;
        if(!string.Equals(uri.Scheme, "https", StringComparison.OrdinalIgnoreCase)) return false;
        string host = uri.Host.ToLowerInvariant();
        return host == "github.com" || host == "api.github.com" || host.EndsWith(".githubusercontent.com");
    }

    internal static Version ParseVersion(string raw) {
        if(string.IsNullOrWhiteSpace(raw)) return null;
        var m = Regex.Match(raw.Trim(), @"(\d+)\.(\d+)(?:\.(\d+))?(?:\.(\d+))?");
        if(!m.Success) return null;
        int major = int.Parse(m.Groups[1].Value);
        int minor = int.Parse(m.Groups[2].Value);
        int build = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0;
        int rev = m.Groups[4].Success ? int.Parse(m.Groups[4].Value) : 0;
        return new Version(major, minor, build, rev);
    }

    internal static bool IsNewer(Version remote, string currentText) {
        var cur = ParseVersion(currentText);
        return remote != null && cur != null && remote > cur;
    }

    internal static string UnescapeJson(string s) {
        if(string.IsNullOrEmpty(s)) return "";
        var sb = new StringBuilder(s.Length);
        for(int i = 0; i < s.Length; i++) {
            char c = s[i];
            if(c == '\\' && i + 1 < s.Length) {
                char n = s[++i];
                switch(n) {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if(i + 4 < s.Length) {
                            int code;
                            if(int.TryParse(s.Substring(i + 1, 4), System.Globalization.NumberStyles.HexNumber, null, out code)) {
                                sb.Append((char)code);
                                i += 4;
                            }
                        }
                        break;
                    default: sb.Append(n); break;
                }
            } else {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }

    static string ExtractJsonString(string json, string key) {
        var m = Regex.Match(json, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
        return m.Success ? UnescapeJson(m.Groups[1].Value) : "";
    }

    internal static ReleaseInfo ParseReleaseJson(string json) {
        if(string.IsNullOrWhiteSpace(json)) return null;
        string tag = ExtractJsonString(json, "tag_name");
        var ver = ParseVersion(tag);
        if(ver == null) return null;
        var info = new ReleaseInfo {
            TagName = tag,
            VersionText = ver.Build > 0 || ver.Revision > 0
                ? string.Format("{0}.{1}.{2}", ver.Major, ver.Minor, ver.Build)
                : string.Format("{0}.{1}.0", ver.Major, ver.Minor),
            ParsedVersion = ver,
            HtmlUrl = ExtractJsonString(json, "html_url"),
            Notes = ExtractJsonString(json, "body").Trim()
        };
        if(!IsAllowedGitHubUrl(info.HtmlUrl)) info.HtmlUrl = ReleasesPage;
        // Locate exact ExpectedAsset download URL in assets array
        var urls = Regex.Matches(json, "\"browser_download_url\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
        foreach(Match m in urls) {
            string u = UnescapeJson(m.Groups[1].Value);
            if(!IsAllowedGitHubUrl(u)) continue;
            if(u.EndsWith("/" + ExpectedAsset, StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(info.AssetUrl)) {
                info.AssetUrl = u;
                info.AssetName = Path.GetFileName(new Uri(u).AbsolutePath);
                if(string.Equals(info.AssetName, ExpectedAsset, StringComparison.OrdinalIgnoreCase)) break;
            }
        }
        return info;
    }

    internal static Task<ReleaseInfo> FetchLatestAsync(CancellationToken ct) {
        return Task.Run(() => {
            if(Environment.GetEnvironmentVariable("EASYCOLOR_NO_NET") == "1") return null;
            ct.ThrowIfCancellationRequested();
            var req = (HttpWebRequest)WebRequest.Create(ApiUrl);
            req.Method = "GET";
            req.UserAgent = "EasyColor/" + Palette.Version;
            req.Accept = "application/vnd.github+json";
            req.Timeout = 8000;
            req.ReadWriteTimeout = 8000;
            using(ct.Register(() => { try { req.Abort(); } catch {} }))
            using(var resp = (HttpWebResponse)req.GetResponse())
            using(var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) {
                string json = sr.ReadToEnd();
                return ParseReleaseJson(json);
            }
        }, ct);
    }

    internal static Task<string> DownloadAndExtractAsync(ReleaseInfo info, Action<int> progress, CancellationToken ct) {
        return Task.Run(() => {
            if(info == null || !IsAllowedGitHubUrl(info.AssetUrl))
                throw new InvalidOperationException("Invalid GitHub download URL.");
            string updateRoot = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "RobinColor", "Updates", "v" + info.VersionText);
            if(Directory.Exists(updateRoot)) Directory.Delete(updateRoot, true);
            Directory.CreateDirectory(updateRoot);
            string zipPath = Path.Combine(updateRoot, ExpectedAsset);
            var req = (HttpWebRequest)WebRequest.Create(info.AssetUrl);
            req.Method = "GET";
            req.UserAgent = "EasyColor/" + Palette.Version;
            req.Timeout = 20000;
            req.ReadWriteTimeout = 20000;
            using(ct.Register(() => { try { req.Abort(); } catch {} }))
            using(var resp = (HttpWebResponse)req.GetResponse()) {
                if(!IsAllowedGitHubUrl(resp.ResponseUri.AbsoluteUri))
                    throw new InvalidOperationException("Unexpected redirect host.");
                long total = resp.ContentLength;
                long done = 0;
                using(var src = resp.GetResponseStream())
                using(var dst = File.Create(zipPath)) {
                    var buf = new byte[64 * 1024];
                    int n;
                    while((n = src.Read(buf, 0, buf.Length)) > 0) {
                        ct.ThrowIfCancellationRequested();
                        dst.Write(buf, 0, n);
                        done += n;
                        if(total > 0 && progress != null)
                            progress((int)Math.Min(100, done * 100 / total));
                    }
                }
            }
            ct.ThrowIfCancellationRequested();
            string extractDir = Path.Combine(updateRoot, "pkg");
            ZipFile.ExtractToDirectory(zipPath, extractDir);
            string installerDir = Path.Combine(extractDir, "EasyColor");
            if(!File.Exists(Path.Combine(installerDir, "Install.ps1")))
                installerDir = extractDir;
            if(!File.Exists(Path.Combine(installerDir, "Install.ps1")))
                throw new InvalidDataException("Downloaded package is missing Install.ps1.");
            return installerDir;
        }, ct);
    }

    internal static void LaunchDeferredInstaller(string installerDir) {
        string navisRoot = "";
        try {
            string exe = Process.GetCurrentProcess().MainModule.FileName;
            if(string.Equals(Path.GetFileName(exe), "Roamer.exe", StringComparison.OrdinalIgnoreCase))
                navisRoot = Path.GetDirectoryName(exe);
        } catch {}
        int pid = Process.GetCurrentProcess().Id;
        string helperPath = Path.Combine(Path.GetDirectoryName(installerDir), "ApplyUpdate.ps1");
        string script =
            "$ErrorActionPreference = 'Stop'\r\n" +
            "Write-Host '==================================================' -ForegroundColor Cyan\r\n" +
            "Write-Host '  EasyColor 更新助手（等待 Navisworks 关闭后自动安装）' -ForegroundColor Cyan\r\n" +
            "Write-Host '==================================================' -ForegroundColor Cyan\r\n" +
            "Write-Host ''\r\n" +
            "Write-Host '请正常保存模型并关闭 Navisworks Manage（本助手绝不会强制关闭你的窗口）...' -ForegroundColor Yellow\r\n" +
            "while (Get-Process -Id " + pid + " -ErrorAction SilentlyContinue) { Start-Sleep -Milliseconds 700 }\r\n" +
            "Start-Sleep -Seconds 1\r\n" +
            "Write-Host '检测到 Navisworks 已关闭，正在自动编译并安装新版 EasyColor...' -ForegroundColor Green\r\n" +
            "& '" + Path.Combine(installerDir, "Install.ps1").Replace("'", "''") + "'" +
            (string.IsNullOrEmpty(navisRoot) ? "" : " -NavisPath '" + navisRoot.Replace("'", "''") + "'") + "\r\n" +
            "Write-Host ''\r\n" +
            "Read-Host '按回车键关闭本窗口'\r\n";
        File.WriteAllText(helperPath, script, new UTF8Encoding(true));
        Process.Start(new ProcessStartInfo {
            FileName = "powershell.exe",
            Arguments = "-NoProfile -ExecutionPolicy Bypass -File \"" + helperPath + "\"",
            UseShellExecute = true
        });
    }
}
}
