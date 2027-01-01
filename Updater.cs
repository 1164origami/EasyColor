// SPDX-License-Identifier: GPL-3.0-only
// Copyright (c) 2026-2027 Robin (https://github.com/1164origami/EasyColor)

using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.IO.Compression;

namespace RobinColor {
internal sealed class ReleaseInfo {
    internal string TagName = "";
    internal string VersionText = "";
    internal Version ParsedVersion;
    internal string HtmlUrl = "";
    internal string AssetUrl = "";
    internal string AssetName = "";
    internal string Sha256 = "";
    internal string Notes = "";
    internal string SourceChannel = "GitHub";
}

internal static class Updater {
    internal const string Repo = "1164origami/EasyColor";
    internal const string ExpectedAsset = "EasyColor.zip";
    const string ApiUrl = "https://api.github.com/repos/" + Repo + "/releases/latest";
    const string RawManifestUrl = "https://raw.githubusercontent.com/" + Repo + "/main/release.json";
    internal const string RepoPage = "https://github.com/" + Repo;
    internal const string ReleasesPage = "https://github.com/" + Repo + "/releases/latest";

    static readonly string[] ManifestFallbacks = {
        "https://fastly.jsdelivr.net/gh/" + Repo + "@main/release.json",
        "https://gcore.jsdelivr.net/gh/" + Repo + "@main/release.json",
        "https://gh-proxy.com/" + RawManifestUrl,
        "https://ghfast.top/" + RawManifestUrl,
        "https://ghproxy.net/" + RawManifestUrl
    };

    static readonly string[] DownloadMirrorPrefixes = {
        "https://gh-proxy.com/",
        "https://ghfast.top/",
        "https://ghproxy.net/",
        "https://mirror.ghproxy.com/"
    };

    static Updater() {
        try {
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

    internal static bool IsValidMirrorPrefix(string prefix) {
        if(string.IsNullOrWhiteSpace(prefix)) return false;
        Uri uri;
        if(!Uri.TryCreate(prefix.Trim(), UriKind.Absolute, out uri)) return false;
        return string.Equals(uri.Scheme, "https", StringComparison.OrdinalIgnoreCase);
    }

    internal static string NormalizeSha256(string raw) {
        if(string.IsNullOrWhiteSpace(raw)) return "";
        var m = Regex.Match(raw, @"\b([0-9a-fA-F]{64})\b");
        return m.Success ? m.Groups[1].Value.ToUpperInvariant() : "";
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
        if(string.IsNullOrEmpty(tag)) tag = ExtractJsonString(json, "version");
        var ver = ParseVersion(tag);
        if(ver == null) return null;
        string notes = ExtractJsonString(json, "body").Trim();
        if(string.IsNullOrEmpty(notes)) notes = ExtractJsonString(json, "notes").Trim();
        string sha = NormalizeSha256(ExtractJsonString(json, "sha256"));
        if(string.IsNullOrEmpty(sha)) {
            var sm = Regex.Match(notes, @"SHA-?256\s*[:：]\s*`?([0-9a-fA-F]{64})`?", RegexOptions.IgnoreCase);
            if(sm.Success) sha = sm.Groups[1].Value.ToUpperInvariant();
        }
        var info = new ReleaseInfo {
            TagName = tag,
            VersionText = string.Format("{0}.{1}.{2}", ver.Major, ver.Minor, ver.Build),
            ParsedVersion = ver,
            HtmlUrl = ExtractJsonString(json, "html_url"),
            Sha256 = sha,
            Notes = notes
        };
        if(!IsAllowedGitHubUrl(info.HtmlUrl)) info.HtmlUrl = ReleasesPage;

        string direct = ExtractJsonString(json, "download_url");
        if(IsAllowedGitHubUrl(direct)) {
            info.AssetUrl = direct;
            info.AssetName = Path.GetFileName(new Uri(direct).AbsolutePath);
        }
        if(string.IsNullOrEmpty(info.AssetUrl)) {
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
        }
        if(string.IsNullOrEmpty(info.AssetUrl)) {
            info.AssetUrl = "https://github.com/" + Repo + "/releases/download/v" + info.VersionText + "/" + ExpectedAsset;
            info.AssetName = ExpectedAsset;
        }
        return info;
    }

    static string FetchText(string url, int timeoutMs, CancellationToken ct) {
        ct.ThrowIfCancellationRequested();
        var req = (HttpWebRequest)WebRequest.Create(url);
        req.Method = "GET";
        req.UserAgent = "EasyColor/" + Palette.Version;
        req.Accept = "application/vnd.github+json, application/json";
        req.Timeout = timeoutMs;
        req.ReadWriteTimeout = timeoutMs;
        using(ct.Register(() => { try { req.Abort(); } catch {} }))
        using(var resp = (HttpWebResponse)req.GetResponse())
        using(var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) {
            return sr.ReadToEnd();
        }
    }

    internal static Task<ReleaseInfo> FetchLatestAsync(CancellationToken ct, string customMirrorPrefix = "") {
        return Task.Run(() => {
            if(Environment.GetEnvironmentVariable("EASYCOLOR_NO_NET") == "1") return null;
            var candidates = new List<KeyValuePair<string, string>>();
            if(IsValidMirrorPrefix(customMirrorPrefix)) {
                string p = customMirrorPrefix.TrimEnd('/') + "/";
                candidates.Add(new KeyValuePair<string, string>("Custom Mirror", p + RawManifestUrl));
            }
            candidates.Add(new KeyValuePair<string, string>("GitHub", ApiUrl));
            foreach(string u in ManifestFallbacks) {
                string host = new Uri(u).Host;
                candidates.Add(new KeyValuePair<string, string>(host, u));
            }
            foreach(var cand in candidates) {
                if(ct.IsCancellationRequested) break;
                try {
                    string json = FetchText(cand.Value, 4500, ct);
                    var info = ParseReleaseJson(json);
                    if(info != null) {
                        info.SourceChannel = cand.Key;
                        return info;
                    }
                } catch(OperationCanceledException) { throw; }
                catch {}
            }
            return null;
        }, ct);
    }

    internal static string ComputeFileSha256(string filePath) {
        using(var sha = SHA256.Create())
        using(var fs = File.OpenRead(filePath))
            return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToUpperInvariant();
    }

    static bool VerifyZipHash(string zipPath, string expectedSha256, bool requireHash) {
        if(string.IsNullOrEmpty(expectedSha256)) return !requireHash;
        return string.Equals(ComputeFileSha256(zipPath), expectedSha256, StringComparison.OrdinalIgnoreCase);
    }

    static void DownloadFile(string url, string destPath, int timeoutMs, bool restrictGitHubRedirect, Action<int> progress, CancellationToken ct) {
        ct.ThrowIfCancellationRequested();
        var req = (HttpWebRequest)WebRequest.Create(url);
        req.Method = "GET";
        req.UserAgent = "EasyColor/" + Palette.Version;
        req.Timeout = timeoutMs;
        req.ReadWriteTimeout = timeoutMs;
        using(ct.Register(() => { try { req.Abort(); } catch {} }))
        using(var resp = (HttpWebResponse)req.GetResponse()) {
            if(restrictGitHubRedirect && !IsAllowedGitHubUrl(resp.ResponseUri.AbsoluteUri))
                throw new InvalidOperationException("Unexpected redirect host.");
            if(!string.Equals(resp.ResponseUri.Scheme, "https", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Insecure redirect blocked.");
            long total = resp.ContentLength;
            long done = 0;
            using(var src = resp.GetResponseStream())
            using(var dst = File.Create(destPath)) {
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
    }

    internal static Task<string> DownloadAndExtractAsync(ReleaseInfo info, Action<int> progress, Action<string> onRoute, CancellationToken ct, string customMirrorPrefix = "") {
        return Task.Run(() => {
            if(info == null || !IsAllowedGitHubUrl(info.AssetUrl))
                throw new InvalidOperationException("Invalid GitHub download URL.");
            string updateRoot = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "RobinColor", "Updates", "v" + info.VersionText);
            if(Directory.Exists(updateRoot)) Directory.Delete(updateRoot, true);
            Directory.CreateDirectory(updateRoot);
            string zipPath = Path.Combine(updateRoot, ExpectedAsset);

            // Build ordered download routes: custom mirror first if set; otherwise try official GitHub first unless manifest came via China mirror.
            var routes = new List<Tuple<string, string, bool>>();
            bool preferMirrors = !string.Equals(info.SourceChannel, "GitHub", StringComparison.OrdinalIgnoreCase);
            if(IsValidMirrorPrefix(customMirrorPrefix)) {
                string p = customMirrorPrefix.TrimEnd('/') + "/";
                routes.Add(Tuple.Create("自定义加速源", p + info.AssetUrl, false));
            }
            if(!preferMirrors) routes.Add(Tuple.Create("GitHub 官方", info.AssetUrl, true));
            foreach(string prefix in DownloadMirrorPrefixes) {
                routes.Add(Tuple.Create(new Uri(prefix).Host, prefix + info.AssetUrl, false));
            }
            if(preferMirrors) routes.Add(Tuple.Create("GitHub 官方", info.AssetUrl, true));

            Exception lastError = null;
            bool downloaded = false;
            foreach(var route in routes) {
                ct.ThrowIfCancellationRequested();
                bool isOfficial = route.Item3;
                if(!isOfficial && string.IsNullOrEmpty(info.Sha256)) continue; // Never trust unhashed mirror downloads!
                if(onRoute != null) onRoute(route.Item1);
                if(progress != null) progress(0);
                try {
                    if(File.Exists(zipPath)) File.Delete(zipPath);
                    DownloadFile(route.Item2, zipPath, isOfficial ? 10000 : 16000, isOfficial, progress, ct);
                    if(!VerifyZipHash(zipPath, info.Sha256, !isOfficial)) {
                        if(File.Exists(zipPath)) File.Delete(zipPath);
                        throw new InvalidDataException("SHA-256 checksum mismatch from " + route.Item1);
                    }
                    downloaded = true;
                    break;
                } catch(OperationCanceledException) { throw; }
                catch(Exception ex) {
                    lastError = ex;
                    if(File.Exists(zipPath)) { try { File.Delete(zipPath); } catch {} }
                }
            }
            if(!downloaded)
                throw new IOException("所有下载通道均失败（" + (lastError == null ? "请检查网络" : lastError.Message) + "）。");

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
