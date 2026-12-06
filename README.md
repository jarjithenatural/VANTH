# VANTH

A first-person movement game in Unity 6 set in a suspended world of floating brutalist concrete above an overcast sea of clouds. You run, slide, jump and surf from one monumental structure to the next.

## Requirements

- **Unity 6000.6.12f1** (Unity 6), Universal Render Pipeline 17.6
- Input System package (already in `Packages/manifest.json`)

## Opening the project

1. Clone the repo: `git clone https://github.com/jarjithenatural/VANTH.git`
2. In Unity Hub choose **Add > Add project from disk** and pick the cloned folder. Open it with 6000.6.12f1.
   - The first import rebuilds `Library/` and takes a few minutes.
3. Open **`Assets/Scenes/VANTH_Suspended.unity`** (also first in Build Settings) and press **Play**.

## Controls

| Action | Input |
|---|---|
| Move | W A S D |
| Look | Mouse |
| Jump | Space (or mouse wheel) |
| Slide / crouch | Ctrl, C or Shift (hold while running) |
| Respawn at last checkpoint | R |
| Toggle speed HUD | F1 |
| Release cursor | Esc |

## Movement

Source-style movement with a collide-and-slide motor (`Assets/Parkour_Stage1_Movement/.../Scripts/Player`).

- **Run:** 13 m/s top speed, snappy acceleration and stops.
- **Slide:** hold crouch above 7 m/s. You get a boost to at most 22 m/s, low friction, and slopes speed you up. The body drops to 0.9 m so you fit under 1.2 m gaps. Steer by looking; release to stand and keep running.
- **Air strafe:** turn the mouse while holding A or D in the air to gain speed.
- **Surf:** slopes steeper than 45° are surf surfaces. Hold A or D toward the ramp and look along it, and you glide with no friction.

All tuning lives in `Assets/Parkour/Settings/MovementSettings_Default.asset`. Changes made during Play Mode are kept.

## The route (VANTH_Suspended)

| # | Zone | Movement |
|---|---|---|
| 0 | **Threshold**: spawn under a coffered canopy | – |
| 1 | **Long Gallery**: 200 m deck under portal frames | run |
| 2 | **Compression Hall**: descending hall with 1.2 m slide gates and a low tunnel | slide |
| 3 | **Broken Causeway**: floating fragments over the void | jump |
| 4 | **Plinth**: monumental platform with stepped tower | run, climb |
| 5 | **Fin 1**: 280 m curved triangular surf ridge | surf |
| 6 | **Transfer Island** | – |
| 7 | **Fin 2**: second surf ridge descending to the finale | surf |
| 8 | **Sanctum**: terminus under a colossal frame and hovering monolith | – |

The world also includes distant megastructures, floating fragments, layered cloud planes, billboard cloud masses, a custom overcast sky shader (`Assets/Art/Sky`) and exponential fog. Checkpoints respawn you when you fall.

## Rebuilding the map

The whole map is generated from code, with no imported art:

- **VANTH > Build Suspended Map** (`Assets/Editor/VanthMapBuilder.cs`) regenerates:
  - the scene
  - meshes, materials and prefabs in `Assets/VANTH_Map/`
  - procedural concrete and cloud textures in `Assets/Art/Textures/`
- Edit the builder and run the menu again to change the layout.
- To use real CC0 concrete scans, drop ambientCG-style `*_Color` / `*_NormalGL` textures into `Assets/Art/Textures/External/` and rebuild.

## Repository layout

- `Assets/Editor/`: map, mesh and texture builders (editor-only).
- `Assets/Parkour_Stage1_Movement/`: player movement, motor, camera and input.
- `Assets/Scripts/`: checkpoints and environment behaviours.
- `Assets/Scenes/`: `VANTH_Suspended` (main), plus the older test scenes.
- `AgentScripts/`: editor automation used for play-testing, kept outside `Assets/` so it is not compiled into the game:
  - `PlayTest.cs`: bots for run, slide, jump and surf.
  - `Shot.cs`: screenshots.
  - `ApplyTuning.cs`

`Library/`, `Temp/`, `Obj/`, `Build/`, `Logs/` and `UserSettings/` are git-ignored.
