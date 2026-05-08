## Profiles Available in VintageStreamProxy

As VintageStreamProxy was developed mostly for use with Windows Media Player, so please give me some slack. There are a lot of built-in profiles, some are fun, some are cursed and some are placeholders for future ideas with the project.

#### Transcoding Mode

- 

| Profile   | Container | Video Codec | Audio Codec | Video Bitrate | Audio Bitrate | Audio Hertz | Audio Channels | Comments |
|:---------:|:---------:|:-----------:|:-----------:|:-------------:|:-------------:|:-----------:|:--------------:| -------- |
| default   |           |             |             |               |               |             |                |          |
| potato    |           |             |             |               |               |             |                |          |
| spud      |           |             |             |               |               |             |                |          |
| mpeg1     |           |             |             |               |               |             |                |          |
| realmedia |           |             |             |               |               |             |                |          |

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

**Why ASF container for audio?** Windows Media Player apparently requires a video stream even for non-video formats like audio-only. So we fake a video stream by telling FFMPEG to encode nothing on that track. Don't ask me, I didn't design the format nor the player!

#### Cursed Mode

Stay away from these. These are cursed and give both Claude and I nightmares. If you choose to use them and things randomly go wrong, pull the power cable. 

*These are only to be used for file serving profiles, which is a feature that this proxy does not currently support. Do NOT use for streaming.*

| Profile   | Container | Video Codec | Audio Codec | Video Bitrate | Audio Bitrate | Audio Hertz | Audio Channels | Resolution |
|:---------:|:---------:|:-----------:|:-----------:|:-------------:|:-------------:|:-----------:|:--------------:|:----------:|
| win31     | AVI       | Cinepak     | PCM U8      | 350 kb/s      | N/A           | 22050       | 1              | 240x180    |
| os2_warp4 | AVI       | Cinepak     | PCM uLaw    | 500 kb/s      | N/A           | 22050       | 1              | 320x240    |

### Profile Notes

- **Why ASF container for audio?**
  Windows Media Player apparently requires a video stream even for non-video formats like audio-only. So we fake a video stream by telling FFMPEG to encode nothing on that track. Don't ask me, I didn't design the format nor the player!

- **RealMedia?!**
  This is actually a joke profile, but as Claude puts it: *This isn't actually RealMedia. RealMedia codecs are patent-encumbered and unencodable in modern open-source software. This profile recreates the experience of RealVideo content circa 2001 (postage-stamp resolution, 8 fps, telephony-bandwidth audio) using MS-MPEG4v2 in ASF — formats your retro Win9x box can actually decode. The vibe is faithful even if the bits aren't.*

- **MS GSM Codec**
  This codec is like wannabe ASMR but it's not ASMR but it actually is. Seriously. I haven't tested it on any specific streams but I tried it on some music and what a... cursed - if that's even the right word - experience.
