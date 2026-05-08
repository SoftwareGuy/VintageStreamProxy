// VintageStreamProxy: Stream Youtube and Twitch to
// vintage devices using the power of OSS.
// Written by Coburn64 (SoftwareGuy) with assistance
// from Claude Opus 4.7 for nitty-gritty ffmpeg arguments.
// ===============================================
// This software is licensed under the MIT license.
// Read LICENSE.md for more information.
// ===============================================
// Requires `ffmpeg` and `yt-dlp` on $PATH.
// Run the application with `dotnet run`. Then point a
// compatible media player at any of the following:
//   http://<linux-host>:33000/youtube/[profileName]?v=dQw4w9WgXcQ
//   http://<linux-host>:33000/twitch/[profileName]?user=someStreamer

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

    return await StreamSourceAsAsf($"https://www.twitch.tv/{user}", ctx, log, p, true);
});

// -> Health check
app.MapGet("/health", () => Results.Ok("ok"));

// ---- Kickstart --------------------------------------------------------------
Console.WriteLine("VintageStreamProxy is starting up...");
await ProfileEncoderSanityCheck();
app.Run("http://0.0.0.0:33000");

// ---- Pipeline ---------------------------------------------------------------
static async Task<IResult> StreamSourceAsAsf(string sourceUrl, HttpContext ctx, ILogger log, Profile profile, bool isLive = false)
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
    using var ffmpeg = ffmpegBootstrap(directUrl, log, profile, isLive);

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
    psi.ArgumentList.Add("best[height<=480][acodec!=none]/best");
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

    var firstUrl = stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();

    if (string.IsNullOrEmpty(firstUrl))
        throw new InvalidOperationException("yt-dlp returned no URL.");

    return firstUrl;
}

// Kickstarts FFMPEG.

static Process ffmpegBootstrap(string inputUrl, ILogger log, Profile profile, bool isLive = false)
{
    var psi = new ProcessStartInfo("ffmpeg")
    {
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false
    };

    // --- Input ---
    psi.ArgumentList.Add("-hide_banner");
    psi.ArgumentList.Add("-loglevel");
    psi.ArgumentList.Add("warning");

    // Pace input at native frame rate (smoother live)
    // Only specify this if we're not on a twitch endpoint or we
    // risk ffmpeg being weird
    if (!isLive) psi.ArgumentList.Add("-re");

    psi.ArgumentList.Add("-i"); psi.ArgumentList.Add(inputUrl);

    // Assemble the arguments.
    // -> Video args
    foreach (var a in profile.VideoArgs)
        psi.ArgumentList.Add(a);
    // -> Audio args
    foreach (var a in profile.AudioArgs)
        psi.ArgumentList.Add(a);
    // -> Container args
    foreach (var a in profile.ContainerArgs)
        psi.ArgumentList.Add(a);
    // -> Pipe mode
    psi.ArgumentList.Add("pipe:1");

    // Start it up.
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
        catch {
            /* process ended */
            log.LogInformation("ffmpeg apparently exited.");
        }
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

static async Task ProfileEncoderSanityCheck() {
    foreach (var (name, profile) in Profiles.All)
    {
        var psi = new ProcessStartInfo("ffmpeg") {
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        psi.ArgumentList.Add("-hide_banner");
        psi.ArgumentList.Add("-loglevel"); psi.ArgumentList.Add("error");
        psi.ArgumentList.Add("-f"); psi.ArgumentList.Add("lavfi");
        psi.ArgumentList.Add("-i"); psi.ArgumentList.Add("anullsrc=r=44100:cl=stereo");
        psi.ArgumentList.Add("-f"); psi.ArgumentList.Add("lavfi");
        psi.ArgumentList.Add("-i"); psi.ArgumentList.Add("color=c=black:s=320x240:r=15");
        psi.ArgumentList.Add("-t"); psi.ArgumentList.Add("0.5");
        foreach (var a in profile.VideoArgs)     psi.ArgumentList.Add(a);
        foreach (var a in profile.AudioArgs)     psi.ArgumentList.Add(a);
        foreach (var a in profile.ContainerArgs) psi.ArgumentList.Add(a);
        psi.ArgumentList.Add("-y"); psi.ArgumentList.Add("/dev/null");

        using var p = Process.Start(psi)!;
        var stderr = await p.StandardError.ReadToEndAsync();
        await p.WaitForExitAsync();

        if (p.ExitCode != 0)
            Console.WriteLine($"Sanity Check: Profile '{name}' failed validation:\n{stderr}");
        else
            Console.WriteLine($"Sanity Check: Profile '{name}' validated ✓");
    }
}

public record Profile(
    string ContentType,
    string[] VideoArgs,
    string[] AudioArgs,
    string[] ContainerArgs,
    bool IsRealMedia = false);

public static class Profiles
{
    public static readonly Dictionary<string, Profile> All = new()
    {
        // ---- Generics -------------------------------------------------------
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
            VideoArgs: ["-c:v", "mpeg1video", "-b:v", "300k", "-maxrate", "400k",
            "-bufsize", "600k", "-s", "240x180", "-r", "24", "-bf", "0"],
            AudioArgs: ["-c:a", "mp2", "-b:a", "48k", "-ar", "22050", "-ac", "1"],
            ContainerArgs: ["-f", "mpegts", "-muxrate", "450000"]),

        // Really low end machines
        ["spud"] = new Profile(
            ContentType: "video/mp2t",
            VideoArgs: ["-c:v", "mpeg1video", "-b:v", "55k", "-maxrate", "70k",
            "-bufsize", "140k", "-s", "160x120", "-r", "24",
            "-bf", "0", "-g", "48"],
            AudioArgs: ["-c:a", "mp2", "-b:a", "24k", "-ar", "16000", "-ac", "1"],
            ContainerArgs: ["-f", "mpegts", "-muxrate", "95000"]),

        // ---- Specific Operating Systems ---------------------------------------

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
            "-bufsize", "1500k", "-s", "320x240", "-r", "24", "-bf", "0"],
            AudioArgs: ["-c:a", "mp2", "-b:a", "96k", "-ar", "44100", "-ac", "2"],
            ContainerArgs: ["-f", "mpeg"]),

        // ---- Radio Mode -------------------------------------------------------

        // In case some people want to listen to ASMR or VTubers do VTuber things
        ["radio"] = new Profile(
            ContentType: "audio/mpeg",
            VideoArgs: ["-vn"],
            AudioArgs: ["-c:a", "mp2", "-b:a", "96k", "-ar", "22050", "-ac", "2"],
            ContainerArgs: ["-f", "mpegts", "-muxrate", "80000"]),

        // Standard radio for win98
        ["radio_win98"] = new Profile(
            ContentType: "video/x-ms-asf",  // Yes, video/. ASF treats audio-only as a degenerate case.
            VideoArgs: ["-vn"],
            AudioArgs: ["-c:a", "libmp3lame", "-b:a", "64k", "-ar", "44100", "-ac", "2"],
            ContainerArgs: ["-f", "asf", "-packetsize", "3200",
            "-fflags", "+flush_packets", "-flush_packets", "1"]),

        // High quality radio
        ["radio_win98hq"] = new Profile(
            ContentType: "video/x-ms-asf",
            VideoArgs: ["-vn"],
            AudioArgs: ["-c:a", "libmp3lame", "-b:a", "96k", "-ar", "44100", "-ac", "2"],
            ContainerArgs: ["-f", "asf", "-packetsize", "3200",
            "-fflags", "+flush_packets", "-flush_packets", "1"]),

        // Phone call from 1996
        ["radio_phone"] = new Profile(
            ContentType: "video/x-ms-asf",
            VideoArgs: ["-vn"],
            AudioArgs: ["-c:a", "libmp3lame", "-b:a", "24k", "-ar", "8000", "-ac", "1",
            "-af", "lowpass=f=3400,highpass=f=300"],
            ContainerArgs: ["-f", "asf", "-packetsize", "3200",
            "-fflags", "+flush_packets", "-flush_packets", "1"]),

        // GSM Phone Call, aka "Mobile phone call in a tunnel, 1998"
        ["radio_gsm"] = new Profile(
            ContentType: "video/x-ms-asf",
            VideoArgs: ["-vn"],
            AudioArgs: ["-c:a", "gsm_ms", "-b:a", "13k", "-ar", "8000", "-ac", "1"],
            ContainerArgs: ["-f", "asf", "-packetsize", "3200",
            "-fflags", "+flush_packets", "-flush_packets", "1"]),

        // IMA ADPCM, aka "Sound recorder" voice memo, badly
        ["radio_imadpcm"] = new Profile(
            ContentType: "video/x-ms-asf",
            VideoArgs: ["-vn"],
            AudioArgs: ["-c:a", "adpcm_ima_wav", "-ar", "22050", "-ac", "1"],
            ContainerArgs: ["-f", "asf", "-packetsize", "3200",
            "-fflags", "+flush_packets", "-flush_packets", "1"]),

        // MS ADPCM, aka "Educational CD-ROM narration, 1995"
        ["radio_msadpcm"] = new Profile(
            ContentType: "video/x-ms-asf",
            VideoArgs: ["-vn"],
            AudioArgs: ["-c:a", "adpcm_ms", "-ar", "11025", "-ac", "1"],
            ContainerArgs: ["-f", "asf", "-packetsize", "3200",
            "-fflags", "+flush_packets", "-flush_packets", "1"]),

        // ---- Cursed Stuff ---------------------------------------------------

        // Win3.1 / WfW 3.11 — Cinepak AVI for MPlayer / Media Player 1.x
        // Used for FILE serving, not streaming. Render-to-disk then HTTP GET.
        ["win31"] = new Profile(
            ContentType: "video/x-msvideo",  // standard AVI MIME
            VideoArgs: ["-c:v", "cinepak", "-b:v", "350k", "-s", "240x180",
            "-r", "12", "-bf", "0"],
            AudioArgs: ["-c:a", "pcm_u8", "-ar", "22050", "-ac", "1"],
            ContainerArgs: ["-f", "avi"]),

        // OS/2 Warp 4. File serving profile only. No, do not ask about this.
        ["os2_warp4"] = new Profile(
            ContentType: "video/x-msvideo",
            VideoArgs: ["-c:v", "cinepak", "-b:v", "500k", "-s", "320x240", "-r", "12", "-bf", "0"],
            AudioArgs: ["-c:a", "pcm_mulaw", "-ar", "22050", "-ac", "1"],
            ContainerArgs: ["-f", "avi"]),

        // Faithful recreation of the dialup RealVideo experience without
        // requiring impossible codecs. The character was in the constraints,
        // not the codec.
        ["realmedia"] = new Profile(
            ContentType: "video/x-ms-asf",
            VideoArgs: ["-c:v", "msmpeg4v2",
            "-b:v", "80k", "-maxrate", "100k", "-bufsize", "200k",
            "-s", "176x132", "-r", "8",
            "-bf", "0", "-g", "16",  // keyframe every 2 sec at 8fps
            "-vf", "scale=176:132:flags=neighbor"],  // pixelly downscale
            AudioArgs: ["-c:a", "libmp3lame", "-b:a", "16k", "-ar", "11025", "-ac", "1",
            "-filter_complex", "lowpass=f=2800,highpass=f=200,volume=0.95,anoisesrc=color=pink:amplitude=0.005[n];[a][n]amix"],

            ContainerArgs: ["-f", "asf", "-packetsize", "3200",
            "-fflags", "+flush_packets", "-flush_packets", "1"],
            IsRealMedia: true),
    };
}
