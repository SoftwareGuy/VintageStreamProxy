// VintageStreamProxy — single-file .NET 8 minimal API
//
// Setup:
//   dotnet new web -n VintageStreamProxy
//   cd VintageStreamProxy
//   # replace Program.cs with this file
//   dotnet run
//
// Then from your Win98 box, point WMP at:
//   http://<linux-host>:33000/youtube?v=dQw4w9WgXcQ
//   http://<linux-host>:33000/twitch?user=someStreamer
//
// Requires `ffmpeg` and `yt-dlp` on $PATH.

using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Text.RegularExpressions;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddSimpleConsole(o => { o.SingleLine = true; o.TimestampFormat = "HH:mm:ss "; });
var app = builder.Build();

// ---- Routes -----------------------------------------------------------------

// -> YouTube
app.MapGet("/youtube/{profile?}",
           async ([FromRoute] string? profile, [FromQuery] string v, HttpContext ctx, ILogger<Program> log) =>
{
    if (!IsValidYouTubeId(v))
        return Results.BadRequest("Invalid YouTube video id.");

    if (!Profiles.All.TryGetValue(profile ?? "default", out var p))
        return Results.BadRequest($"Unknown profile. Try: {string.Join(", ", Profiles.All.Keys)}");

    return await StreamSourceAsAsf($"https://www.youtube.com/watch?v={v}", ctx, log, p);
});

// -> Twitch
app.MapGet("/twitch/{profile?}",
           async ([FromRoute] string? profile, [FromQuery] string user, HttpContext ctx, ILogger<Program> log) =>
{
    if (!IsValidTwitchUser(user))
        return Results.BadRequest("Invalid Twitch username.");

    if (!Profiles.All.TryGetValue(profile ?? "default", out var p))
        return Results.BadRequest($"Unknown profile. Try: {string.Join(", ", Profiles.All.Keys)}");

    return await StreamSourceAsAsf($"https://www.twitch.tv/{user}", ctx, log, p);
});

// -> Health check
app.MapGet("/health", () => Results.Ok("ok"));

app.Run("http://0.0.0.0:33000");

// ---- Pipeline ---------------------------------------------------------------
static async Task<IResult> StreamSourceAsAsf(string sourceUrl, HttpContext ctx, ILogger log, Profile profile)
{
    var ct = ctx.RequestAborted;
    log.LogInformation("Resolving stream URL for {Source}", sourceUrl);

    string directUrl;
    try
    {
        directUrl = await ResolveWithYtDlp(sourceUrl, ct);
    }
    catch (Exception ex)
    {
        log.LogError(ex, "yt-dlp failed for {Source}", sourceUrl);
        return Results.StatusCode(StatusCodes.Status502BadGateway);
    }

    // Tell WMP this is a live ASF stream, not a file to download.
    ctx.Response.ContentType = profile.ContentType;
    ctx.Response.Headers.CacheControl = "no-cache";
    ctx.Response.Headers.Pragma = "no-cache";

    log.LogInformation("Starting ffmpeg pipeline -> client {Client}", ctx.Connection.RemoteIpAddress);
    using var ffmpeg = StartFfmpeg(directUrl, log, profile);

    try
    {
        // Pipe ffmpeg's stdout straight into the HTTP response body.
        await ffmpeg.StandardOutput.BaseStream.CopyToAsync(ctx.Response.Body, bufferSize: 16 * 1024, ct);
    }
    catch (OperationCanceledException)
    {
        log.LogInformation("Client disconnected — tearing down pipeline.");
    }
    catch (Exception ex)
    {
        log.LogWarning(ex, "Pipeline error.");
    }
    finally
    {
        if (!ffmpeg.HasExited)
        {
            try { ffmpeg.Kill(entireProcessTree: true); } catch { /* already gone */ }
        }
    }

    return Results.Empty;
}

// Use yt-dlp -g to get a direct streamable URL without actually downloading the media.
// For live (Twitch), this will be an .m3u8; for YouTube VOD, a googlevideo.com URL.
static async Task<string> ResolveWithYtDlp(string sourceUrl, CancellationToken ct)
{
    var psi = new ProcessStartInfo("yt-dlp")
    {
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false
    };
    psi.ArgumentList.Add("-g");
    psi.ArgumentList.Add("-f");
    // Cap quality — Win98 boxes can't decode 1080p anyway, and this saves ffmpeg work.
    psi.ArgumentList.Add("best[height<=480]/best");
    psi.ArgumentList.Add("--no-warnings");
    psi.ArgumentList.Add(sourceUrl);

    using var p = Process.Start(psi)!;
    var stdoutTask = p.StandardOutput.ReadToEndAsync(ct);
    var stderrTask = p.StandardError.ReadToEndAsync(ct);
    await p.WaitForExitAsync(ct);
    var stdout = await stdoutTask;
    var stderr = await stderrTask;

    if (p.ExitCode != 0)
        throw new InvalidOperationException($"yt-dlp exit {p.ExitCode}: {stderr}");

    var firstUrl = stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    .FirstOrDefault();
    if (string.IsNullOrEmpty(firstUrl))
        throw new InvalidOperationException("yt-dlp returned no URL.");
    return firstUrl;
}

static Process StartFfmpeg(string inputUrl, ILogger log, Profile profile)
{
    var psi = new ProcessStartInfo("ffmpeg")
    {
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false
    };

    // --- Input ---
    psi.ArgumentList.Add("-hide_banner");
    psi.ArgumentList.Add("-loglevel"); psi.ArgumentList.Add("warning");
    psi.ArgumentList.Add("-re");                 // pace input at native frame rate (smoother live)
    psi.ArgumentList.Add("-i"); psi.ArgumentList.Add(inputUrl);


    // OLD CODE - KEPT FOR CROSSCHECKING
    /*
    // --- Video: WMV2 in ASF, 320x240@15fps, no B-frames (cheaper to decode on a P2/P3) ---
    psi.ArgumentList.Add("-c:v"); psi.ArgumentList.Add("wmv2");
    psi.ArgumentList.Add("-b:v"); psi.ArgumentList.Add("600k");
    psi.ArgumentList.Add("-maxrate"); psi.ArgumentList.Add("700k");
    psi.ArgumentList.Add("-bufsize"); psi.ArgumentList.Add("1200k");
    psi.ArgumentList.Add("-s"); psi.ArgumentList.Add("320x240");
    psi.ArgumentList.Add("-r"); psi.ArgumentList.Add("15");
    psi.ArgumentList.Add("-bf"); psi.ArgumentList.Add("0");
    psi.ArgumentList.Add("-g"); psi.ArgumentList.Add("30"); // keyframe every 2s (helps mid-stream join)

    // --- Audio: WMA2, 22.05 kHz mono ---
    psi.ArgumentList.Add("-c:a"); psi.ArgumentList.Add("wmav2");
    psi.ArgumentList.Add("-b:a"); psi.ArgumentList.Add("64k");
    psi.ArgumentList.Add("-ar"); psi.ArgumentList.Add("22050");
    psi.ArgumentList.Add("-ac"); psi.ArgumentList.Add("1");

    // --- Container: ASF, flushed packet-by-packet so WMP starts playing ASAP ---
    psi.ArgumentList.Add("-f"); psi.ArgumentList.Add("asf");
    psi.ArgumentList.Add("-packetsize"); psi.ArgumentList.Add("3200");
    psi.ArgumentList.Add("-fflags"); psi.ArgumentList.Add("+flush_packets");
    psi.ArgumentList.Add("-flush_packets"); psi.ArgumentList.Add("1");
    */

    foreach (var a in profile.VideoArgs)     psi.ArgumentList.Add(a);
    foreach (var a in profile.AudioArgs)     psi.ArgumentList.Add(a);
    foreach (var a in profile.ContainerArgs) psi.ArgumentList.Add(a);
    psi.ArgumentList.Add("pipe:1");

    var p = Process.Start(psi)!;

    // CRUCIAL: drain stderr on a background task. If you don't, ffmpeg's stderr buffer fills
    // up after a few seconds and the process blocks on write() — and your stream just stops.
    // (This is the .NET process-piping classic; figuratively, leg-removal grade.)
    _ = Task.Run(async () =>
    {
        try
        {
            string? line;
            while ((line = await p.StandardError.ReadLineAsync()) != null)
                log.LogDebug("ffmpeg: {Line}", line);
        }
        catch { /* process ended */ }
    });

    return p;
}

// ---- Input validation -------------------------------------------------------
// Anything we feed to yt-dlp is also being interpolated into a URL, so we keep
// the surface area dead simple: strict allow-list per route.

static bool IsValidYouTubeId(string s) =>
!string.IsNullOrEmpty(s) && Regex.IsMatch(s, @"^[A-Za-z0-9_-]{11}$");

static bool IsValidTwitchUser(string s) =>
!string.IsNullOrEmpty(s) && Regex.IsMatch(s, @"^[A-Za-z0-9_]{3,25}$");

// ---- Profiles -------------------------------------------------------
// Allows us to select the right profile for clients.

public record Profile(
    string ContentType,
    string[] VideoArgs,
    string[] AudioArgs,
    string[] ContainerArgs);

public static class Profiles {
    public static readonly Dictionary<string, Profile> All = new()
    {
        // Default one that should work if Windows Media Player is above version 6.4
        ["default"] = new Profile(
            ContentType: "video/x-ms-asf",
            VideoArgs: ["-c:v", "wmv2", "-b:v", "600k", "-s", "320x240",
            "-r", "15", "-bf", "0", "-g", "30"],
            AudioArgs: ["-c:a", "wmav2", "-b:a", "64k", "-ar", "22050", "-ac", "1"],
            ContainerArgs: ["-f", "asf", "-packetsize", "3200",
            "-fflags", "+flush_packets", "-flush_packets", "1"]),

        // This is for med-low end machines
        ["potato"] = new Profile(
            ContentType: "video/mp2t",
            VideoArgs: ["-c:v", "mpeg1video", "-b:v", "250k", "-maxrate", "300k",
            "-bufsize", "500k", "-s", "240x180", "-r", "12", "-bf", "0"],
            AudioArgs: ["-c:a", "mp2", "-b:a", "48k", "-ar", "22050", "-ac", "1"],
            ContainerArgs: ["-f", "mpegts", "-muxrate", "350000"]),

        // Really low end machines
        ["spud"] = new Profile(
            ContentType: "video/mp2t",
            VideoArgs: ["-c:v", "mpeg1video", "-b:v", "45k", "-maxrate", "55k",
            "-bufsize", "110k", "-s", "160x120", "-r", "10",
            "-bf", "0", "-g", "50"],
            AudioArgs: ["-c:a", "mp2", "-b:a", "24k", "-ar", "16000", "-ac", "1"],
            ContainerArgs: ["-f", "mpegts", "-muxrate", "75000"]),

        // In case some people want to listen to ASMR or VTubers do VTuber things
        ["radio"] = new Profile(
            ContentType: "audio/mpeg",
            VideoArgs: ["-vn"],
            AudioArgs: ["-c:a", "mp2", "-b:a", "64k", "-ar", "22050", "-ac", "2"],
            ContainerArgs: ["-f", "mpegts", "-muxrate", "80000"]),

        // ASF wrapper with universally-present codecs. Most likely to work on fresh Win98SE.
        ["win98"] = new Profile(
            ContentType: "video/x-ms-asf",
            VideoArgs: ["-c:v", "msmpeg4v2", "-b:v", "500k", "-maxrate", "600k",
            "-bufsize", "1000k", "-s", "320x240", "-r", "15", "-bf", "0", "-g", "30"],
            AudioArgs: ["-c:a", "libmp3lame", "-b:a", "64k", "-ar", "22050", "-ac", "1"],
            ContainerArgs: ["-f", "asf", "-packetsize", "3200",
            "-fflags", "+flush_packets", "-flush_packets", "1"]),

        // Pure MPEG-1 program stream. Bypasses ASF entirely.
        ["mpeg1"] = new Profile(
            ContentType: "video/mpeg",
            VideoArgs: ["-c:v", "mpeg1video", "-b:v", "800k", "-maxrate", "1000k",
            "-bufsize", "1500k", "-s", "320x240", "-r", "15", "-bf", "0"],
            AudioArgs: ["-c:a", "mp2", "-b:a", "96k", "-ar", "44100", "-ac", "2"],
            ContainerArgs: ["-f", "mpeg"]),  // NB: "mpeg" not "mpegts" — program stream

        // TRULY CURSED
        // Win3.1 / WfW 3.11 — Cinepak AVI for MPlayer / Media Player 1.x
        // Used for FILE serving, not streaming. Render-to-disk then HTTP GET.
        ["win31"] = new Profile(
            ContentType: "video/x-msvideo",  // standard AVI MIME
            VideoArgs: ["-c:v", "cinepak", "-b:v", "350k", "-s", "240x180",
            "-r", "12", "-bf", "0"],
            AudioArgs: ["-c:a", "pcm_u8", "-ar", "22050", "-ac", "1"],
            ContainerArgs: ["-f", "avi"]),
    };
}
