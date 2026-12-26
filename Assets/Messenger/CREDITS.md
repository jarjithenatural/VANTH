# Messaging device: sources and licences

## Sounds (`Audio/`)

One recording was downloaded. Nothing here was made by a generator, and no commercial ringtone was used.

| Recording | Author | Page | Licence |
|---|---|---|---|
| Eurosignal (sound no. 3571), the call tones of the former European paging service | Joseph Sardin, BigSoundBank | https://bigsoundbank.com/eurosignal-s3571.html | CC0 1.0 / public domain: commercial use and changes allowed, no attribution required. Read on 26 December 2026 on that page and on https://bigsoundbank.com/licenses.html |

Downloaded file: `3571.aiff`, 7,680,336 bytes, 48 kHz, 16 bit, mono,
SHA-256 `4215a3614542620a9cf6644f0d0cb4639b649cd2b14b23db98e5b612bbcf7ae5`.

| Project file | Made from | By |
|---|---|---|
| Device_Ring.wav | two calls of the recording, through the filter of a small loudspeaker | `ArtSource/Audio/Messenger/messenger_sfx.py` |
| Device_Message.wav, Device_Send.wav | short pieces of the same recording | the same script |
| Device_Buzz.wav | calculated (hum of a small motor), no recording | the same script |
| keys, picking up | `Assets/Audio/MemoryStation/Power/Button.wav`, `Detent_03.wav`, already in the project | see `Assets/Audio/MemoryStation/CREDITS.md` |

## Model, pictures, letters

Device, gloved hand, all their maps, the slot icon and the worn glass are own work, made by the scripts in
`ArtSource/Blender/Messenger/`. The letters on the screen are an own 5 x 7 dot alphabet (`Scripts/DotScreen.cs`), no font file.
The print on the case was drawn with the Windows font Bahnschrift; only the finished picture is in the project, not the font.

## Words

`Dialogue/Message_Dialogue_1.txt`: VANTH's own dialogue, approved version. The second and third answers are Noah's lines from the older drafts.
