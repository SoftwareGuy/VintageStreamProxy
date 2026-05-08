## Profiles Available in VintageStreamProxy

As VintageStreamProxy was developed mostly for use with Windows Media Player, please give me some slack. There are a lot of built-in profiles, some are fun, some are cursed and some are placeholders for future ideas with the project.

#### Transcoding Mode

| Profile   | Container | Video Codec | Audio Codec | Video Bitrate | Audio Bitrate | Audio Hertz | Audio Channels | Resolution |
|:---------:|:---------:|:-----------:|:-----------:|:-------------:|:-------------:|:-----------:|:--------------:|:----------:|
| default   | ASF       | WMV2        | WMA2        | 600kb/s       | 64kb/s        | 22050       | 1              | 320x240    |
| potato    | MP2       | MPEG1       | MPEG2       | 300kb/s       | 48kb/s        | 22050       | 1              | 240x180    |
| spud      | MP2       | MPEG1       | MPEG2       | 55kb/s        | 24kb/s        | 16000       | 1              | 160x120    |
| win98     | ASF       | MSMPEG4v2   | MP3         | 500kb/s       | 64kb/s        | 22050       | 1              | 320x240    |
| mpeg1     | MPEG      | MPEG1       | MPEG2       | 800kb/s       | 96kb/s        | 44100       | 2              | 320x240    |
| realmedia | ASF       | MSMPEG4v2   | MP3         | 80kb/s        | 16kb/s        | 11025       | 1              | 176x132    |

**NOTE:** The `realmedia` profile has a caveat. Please see the notes section.

#### Radio Mode

This is where the fun really begins. Ranging from high quality to ASMR/underwater phone calls, we've got you covered.

| Profile       | Container | Codec     | Bitrate | Hertz | Channels | Comments                           |
|:-------------:|:---------:|:---------:|:-------:|:-----:|:--------:|:----------------------------------:|
| radio         | MPEG      | MPEG-2    | 96 Kbps | 22050 | 2        | Good quality                       |
| radio_win98   | ASF       | MPEG-3    | 64 Kbps | 44100 | 2        | Works OOB                          |
| radio_win98hq | ASF       | MPEG-3    | 96 Kbps | 44100 | 2        | Works OOB                          |
| radio_phone   | ASF       | MPEG-3    | 24 Kbps | 8000  | 1        | Phone call from 1996               |
| radio_gsm     | ASF       | MS GSM    | 13 Kbps | 8000  | 1        | Phone call/ASMR in a tunnel, 1998  |
| radio_imadpcm | ASF       | IMA ADPCM | N/A     | 22050 | 1        | Sound recorder voice memo          |
| radio_msadpcm | ASF       | MS ADPCM  | N/A     | 11025 | 1        | Educational CD-ROM Narration, 1995 |

*See notes section why this is all in ASF format other than MPEG.*

#### Cursed Mode

Stay away from these. These are cursed and give both Claude and I nightmares. If you choose to use them and things randomly go wrong, pull the power cable. 

*These are only to be used for file serving profiles, which is a feature that this program does not currently support. Do NOT use for streaming.*

| Profile   | Container | Video Codec | Audio Codec | Video Bitrate | Audio Bitrate | Audio Hertz | Audio Channels | Resolution |
|:---------:|:---------:|:-----------:|:-----------:|:-------------:|:-------------:|:-----------:|:--------------:|:----------:|
| win31     | AVI       | Cinepak     | PCM U8      | 350 kb/s      | N/A           | 22050       | 1              | 240x180    |
| os2_warp4 | AVI       | Cinepak     | PCM uLaw    | 500 kb/s      | N/A           | 22050       | 1              | 320x240    |

### Profile Notes

- **Why ASF container for audio?**
  Windows Media Player apparently requires a video stream even for non-video formats like audio-only. So we fake a video stream by telling FFMPEG to encode nothing on that track. Don't ask me, I didn't design the format nor the player!

- **RealMedia?!**
  This is actually a joke profile, but as Claude puts it: *This isn't actually RealMedia. RealMedia codecs are patent-encumbered and unencodable in modern open-source software. This profile recreates the experience of RealVideo content circa 2001 (postage-stamp resolution, 8 fps, telephony-bandwidth audio) using MS-MPEG4v2 in ASF — formats your retro Win9x box can actually decode. The vibe is faithful even if the bits aren't.*

- **MS GSM Codec:**
  This codec is like wannabe ASMR but it's not ASMR but it actually is. Seriously. I haven't tested it on any specific streams but I tried it on some music and what a... cursed - if that's even the right word - experience.

## The Cursed Rating

Claude wanted me to do this, so here we go...

| Profile           | Vibe                                     | Cursed Level |
|:-----------------:|:----------------------------------------:|:------------:|
| radio_win98       | Reasonable internet radio                | ☆☆☆☆☆        |
| radio_win98hq     | Slightly better internet radio           | ★☆☆☆☆        |
| radio_imadpcm     | CD-ROM narration, 1995                   | ★☆☆☆☆        |
| radio_msadpcm     | Low-budget CD-ROM narration, 1996        | ★☆☆☆☆        |
| radio_phone       | Calling tech support, 1997               | ★★☆☆☆        |
| radio_gsm         | Phone call or ASMR in a tunnel, 1998     | ★★★★☆        |
| realmedia (audio) | Streaming an interview over dialup, 2001 | ★★★☆☆        |

Claude also comments on the RealMedia format: The realmedia profile sits in an interesting middle spot — it's not as audibly bad as GSM, but the *whole package* (postage-stamp video plus thin audio plus the framerate) creates a more deeply uncanny period-accurate experience than any pure-audio profile.

## But but I really want to play streams using RealPlayer...

Claude chimes in...

*If you actually want RealPlayer 8 to play the content, you'll need genuine RealMedia files, which this proxy cannot produce. RealPlayer was a closed ecosystem that only played its own format — it would refuse the ASF streams this proxy generates. The `realmedia` profile recreates the visual and audio character of dialup-era RealVideo using formats Win98's WMP can actually decode. If you really need Real format files, you'll need vintage RealProducer running in a VM, and that's a project unto itself.*

tl;dr: No.


