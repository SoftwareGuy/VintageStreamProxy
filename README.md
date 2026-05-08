## VintageStreamProxy

### What is this?

*A programmer and a Claude instance drove down the synthwave highway, a Pentium II as the passenger and FFMPEG on the radio...* 

This is a video transcoding "proxy" application that sits on a Linux machine, transcoding YouTube and Twitch content for old/vintage machines to be easily digestible. By utilizing the power of NET 8.0, yt-dlp and FFMPEG, retro computers can now playback modern day videos, streamed from YouTube or Twitch.

**Tested and confirmed working with Windows 98SE and Windows Media Player 6.4!**

### Why?

Newer is not always better. I have a strong passion for retro computing, as the past is full of machines that made what the computing landscape it is today. Just like any other thing - be it cars, motorbikes or even phones - many people out there preserve them and keep them running to this very day. 

A old machine can't play Full HD 1080p60 content - it might dream it could, but in reality it simply would explode. That's where this project comes into play - by transcoding the modern stream to a old format, old machines can play YouTube and Twitch on that old faithful CRT. From an idea to a fully working "gold" v1.0 in just ~6 hours and adrenaline on overdrive... this is the end result and *I didn't get to bed until 3 AM the next morning.*

## Compatibility

Confirmed working on real hardware with a fresh Windows 98SE (installed by Windows 9x QuickInstall project), Windows Media Player 6.4 and Internet Explorer 6 SP1 connected via a 100Mbps LAN adapter.

Windows 3.1 unfortunately won't be able to join us for the ride, it's too old and has no concept of HTTP media streaming. Windows 95 untested.

## Quickstart

### Building

Bulding VinageStreamProxy is fairly easy. Please follow the BUILDING.md file's instructions.

### Running

**IMPORTANT:** VintageStreamProxy requires `yt-dlp` and `ffmpeg` to be installed. You may need to install a "restricted codecs" version of ffmpeg if your Linux distro does weird packaging. Under Arch Linux and related derivatives, you can simply do `pacman -Sy yt-dlp ffmpeg` and all dependencies will be satisified.

There's two ways to run VintageStreamProxy. 

1. **Easy Mode:** You can simply download a release, unpack and run it in the terminal. I've built the executable as a "self contained" release - no need for the NET 8.0 runtime as it's included.

2. Not-So-Easy Mode: In the directory you cloned the repository to - and you followed the steps in the Building section above - run `dotnet run`. For example:  

```
cd /home/user/Dev/VintageStreamProxy
dotnet run
(...)
```

Let the application do startup tasks and complete sanity checks for profile encoding. Once that's done, you are ready to connect.

## Connecting

**IMPORTANT:** Do **not** expose VintageStreamProxy to the outside world. It listens on all interfaces by default, which means if your computer is exposed to the internet directly... then people might be able to abuse it and waste resources. You can change this to a local IP in the code or simply just shield access to port 33000 from the outside world in that case.

Once VintageStreamProxy is running and sanity checks pass, make sure your old machine has a *working LAN connection*, in the sense that it can talk to your network. Ping the gateway (for example, `192.168.1.1`) from the machine - if you get successful replies then this will likely work.

Ensure you open port 33000 on any firewall software you may be running on the host. Then use one of the two options shown below, assuming your machine is at `192.168.100.50`...

- `http://192.168.100.50:33000/youtube?v=dQw4w9WgXcQ` - grab the video with that ID and pass it back using "default" profile.
- `http://192.168.100.50:33000/twitch?user=STREAMER_NAME_HERE` - where **STREAMER_NAME_HERE** could be coburn64, retroswim, fractalmindmike, etc...)

Without the profile portion of the string, VintageStreamProxy will transcode the stream using the default profile which this may or may not work with your video player. To use a profile, try one of the following:

- `http://192.168.100.50:33000/youtube/profile_goes_here?v=dQw4w9WgXcQ`
- `http://192.168.100.50:33000/twitch/profile_goes_here?user=STREAMER_NAME_HERE`

See Profiles (below) for the list of built-in profiles you can choose. If one is invalid, you'll get an error and need to pick a valid one.

For laughs, you can also change the IP address in the above examples to `localhost` as well. This allows you to see what a vTuber would look like if they were back in the 90s.

## Profiles

There are a lot of built-in profiles, most of which are MPEG or Microsoft's ASF format. 

Originally, I was going to include the list here but after some thought, I moved it to [[PROFILES.md]] - so take a look at that file.

As VintageStreamProxy was developed mostly for use with Windows Media Player, please give me some slack. And yes, RealPlayer can come along for the ride, eventually.

### Stream Profiles

There are a lot of built-in profiles, some are fun, some are cursed and some are placeholders for future ideas with the project.

#### Transcoding Mode

- `default`
- `potato`
- `spud`
- `win98`
- `mpeg1`

#### Radio Mode

This is where the fun really begins. Ranging from high quality to ASMR/underwater phone calls, we've got you covered.

- `radio`: MPEG Container, MPEG-2, 96kbps, 22050Hz, Stereo.
- `radio_win98`: ASF Container, MPEG-3, 64kbps, 44100Hz, Stereo
- `radio_win98hq`: ASF Container, MPEG-3, 96kbps, 44100Hz, Stereo
- `radio_phone`: ASF Container, MPEG-3, 24kbps, 8kHz, Mono. *Phone call from 1996.*
- `radio_gsm`: ASF Container, MS GSM Codec, 13kbps, 8000Hz, Mono. *Mobile phone call in a tunnel, 1998.*
- `radio_imadpcm`: ASF Container, IMA ADPCM Codec, 22050Hz, Mono. *Sound recorder voice memo, badly.*
- `radio_msadpcm`: ASF Container, MS ADPCM Codec, 11025Hz, Mono. *Educational CD-ROM narration, 1995.*

**Why ASF container for audio?**
Windows Media Player apparently requires a video stream even for non-video formats like audio-only. So we fake a video stream by telling FFMPEG to encode nothing on that track. Don't ask me, I didn't design the format nor the player!

#### Cursed Mode

Stay away from these. These are cursed and give both Claude and I nightmares. If you choose to use them and things randomly go wrong, pull the power cable. 

- `win31`: AVI Container, 240x180, Cinepak Video at 350kb/s, PCM Unsigned 8bit at 22050Hz, Mono. *File serving only profile - do not use for streaming.*
- `os2_warp4`: AVI Container, 320x240, Cinepak Video at 500kb/s, PCM uLaw at 22050Hz, Mono. *File serving only profile - do not use for streaming.*

## Was this made with AI?

Short answer: Yes, partially.

Long answer: Read on before you hit me with the whole "AI bad" retort.

Claude Opus 4.7 was used to assist the development of this program. There is nothing wrong with that. Heck, the original concept plan (the "plan at 30,000 feet") was drafted after I said "is this possible?" with some concerns that immediately came to mind. We walked through the concerns, thought up workarounds, and I drew up the blueprint sketch. Claude turned it into a flowchart.

Some issues during testing occurred. WMP 6.4 threw some cryptic errors like "0xC00D0015". Searches yielded results that weren't fruitful - or forum posts with people not getting answers - one initial post and the thread is history.

Claude and I were able to narrow it down to WMP 6.4 just not liking a certain combination of codecs - meaning that it did understand the streaming format, but choked on the data payloads coming in.

You could call this project vibe coded, but I'd correct you. It's more than just throw a prompt to Claude and let it do the work - I genuinely learned things, and there was lots of testing and improvements along with debugging. 

Claude was very eager to hear how the real hardware tests went, and it too was satisfied that it was all taking shape.

If you're against vibe coded software, then that's fine. You're more than welcome to not use this software if it goes against your stance. Just understand that there was a real human behind the wheel, Claude was the one holding the map, and a vintage computer was in the back seats.

## Reflection

Honestly, this project was a lot of fun. 

I learned a lot about old codecs and using C# Top Level Statements took me a while to grasp as I'm used to traditional format - not one file logic programs. Claude baited me with a rick roll as the test youtube video. I was both in denial that this was working and also amused at Claude's choice of video, but it felt great to see it in action first try.

I know this project doesn't mean much in the grand scheme of things - heck, all hardware dies eventually. But I made an outlandish idea a reality - sure, credit has to be given to Claude as it did assist me throughout the journey. I'm happy with that.

If this project allows you to pop a retro machine on your bench with a CRT and a favourite streamer as background noise, then I'm glad. It works for me, if it works for you then that's a bonus.

### Things that surprised me

- `Stderr` landmine: If you don't drain that error buffer, the shitter gets clogged and things just break. Odd, but that's a thing.
- MPEG-TS is post WMV9: I thought some MPEG stuff would be older than Windows Media Video, but apparently not. I do know MPEG2 video formats were used on DVD, so maybe Windows 98 was a little behind the times.
- Some profiles, such as the radio formats were a pain in the ass. Some codecs do not accept or work as intended if you specify a bitrate. You just specify the frequency and let it do the math.

## What next?

This is not the end of the journey. Stay tuned for future updates...