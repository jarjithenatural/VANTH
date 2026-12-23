# Stalker voice and foley: credits and licence

All 45 clips in this folder (`Voice/`, `Foley/`) are **original and synthesized for VANTH**. They were generated
offline by `ArtSource/Audio/Stalker/vanth_stalker_voice.py` (numpy only, run with Blender's bundled Python). No
recordings, samples, sound libraries or third-party audio of any kind were used. There is nothing to attribute and no
licence condition attached: they belong to the project like its code.

How to regenerate them (the same seeds give the same files):

    "C:\Program Files\Blender Foundation\Blender 5.3\5.3\python\bin\python.exe" ArtSource/Audio/Stalker/vanth_stalker_voice.py [output folder]

| Set | Files | Used for (StalkerVoice / StalkerBody) |
|---|---|---|
| Breath loops | STK_Breath_Calm, STK_Breath_Hunt | ambient breathing, crossfaded calm ↔ hunting |
| Close breath | STK_BreathClose_0-3 | heard only within a few metres (behind the locker door) |
| Distant calls | STK_CallFar_0-2 | while wandering, only when you are far away |
| Throat | STK_Throat_0-4 | wandering, suspicion, waking |
| Investigate | STK_Investigate_0-3 | investigating, searching |
| Detect | STK_Detect_0-3 | the moment it sees you (followed by a scream) |
| Scream | STK_Scream_0-2 | after detection |
| Pursuit | STK_Pursuit_0-4 | during a chase, more often as it goes on |
| Lost | STK_Lost_0-2 | when it loses you |
| Found hidden | STK_FoundHide_0-2 | when it tears open a hiding place with you inside |
| Hand plants | Foley/STK_HandPlant_0-3 | its knuckles hitting the stone while it accelerates |
| Skids | Foley/STK_Skid_0-2 | hard stops and sharp turns |
| Drag | Foley/STK_Drag_0-1 | its fingers dragging on the floor while it stalks |
