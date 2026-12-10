# Citadel interior audio: sources and licences

Every recorded sound in this folder is **CC0 1.0 Universal (public domain dedication)**:
free for personal and commercial use, modification allowed, no attribution required.
Credit is given anyway. Licence text: https://creativecommons.org/publicdomain/zero/1.0/

The licence of each pack was checked on its download page on 2026-12-10.
Files were renamed (prefix = use, then creator, then original name). The only processing is
Unity's import (forced to mono, Vorbis), plus pitch, volume and filtering at runtime.

| Files here | Original files | Pack, creator | Source URL | Licence |
|---|---|---|---|---|
| `Footsteps/Concrete_Kenney_00..09.ogg` | `footstep00..09.ogg` | "50 RPG sound effects" (RPGsounds_Kenney.zip), Kenney Vleugels (kenney.nl) | https://opengameart.org/content/50-rpg-sound-effects | CC0 (also stated in the pack's `license.txt`) |
| `Ambience/Resonance_Kenney_metalPot1/2.ogg`, `Ambience/Creak_Kenney_creak1..3.ogg` | `metalPot1/2.ogg`, `creak1..3.ogg` | same pack, Kenney | same | CC0 |
| `Footsteps/MetalLayer_BMacZero_*.wav`, `Ambience/Resonance_BMacZero_bong1.wav` | `thud2.wav`, `thud3.wav`, `clink1_0.wav`, `clink2.wav`, `bong1.wav` | "Metal impact sounds", BMacZero | https://opengameart.org/content/metal-impact-sounds | CC0 |
| `Footsteps/MetalLayer_rubberduck_sheet05/06.ogg`, `Ambience/Creak_rubberduck_squeak01/02.ogg`, `Ambience/Settle_rubberduck_cracking01..04.ogg` | `metal_sheet_05/06.ogg`, `wood_squeak_01/02.ogg`, `wood_cracking_01..04.ogg` | "100 CC0 metal and wood SFX", rubberduck | https://opengameart.org/content/100-cc0-metal-and-wood-sfx | CC0 |

The Fantozzi gravel steps first chosen for stone floors were moved to `Assets/Audio/Footsteps/Gravel/` (see the CREDITS there): too crunchy for solid stone. Stone floors now use the Kenney steps, darkened, with a synthesized solid-ground body.

## Synthesized (no licence needed)

Generated in code at runtime (`Assets/Citadel/Scripts/CitadelSfx.cs`, `CitadelFootsteps.cs`, `CitadelSoundscape.cs`):
the drone, far structural booms, the sub-rumble bed, the air at openings, the landing body thump, the solid-ground step body, and the slide scrape.
These were written for VANTH and contain no third-party audio.

## Not used

Kenney's "Impact Sounds" pack (kenney.nl, CC0) was the first choice for metal steps, but kenney.nl refuses
scripted downloads, so the CC0 packs above were used instead. No game soundtrack, ripped game audio,
voice or unlicensed sound is included.
