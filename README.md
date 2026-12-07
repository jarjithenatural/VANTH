# VANTH

*Carry the light.*

VANTH is a first-person movement game in Unity 6. The world is a city of floating brutalist concrete suspended above an overcast sea of clouds. You carry a dying ember from one column of light to the next by running, sliding, jumping and surfing across monumental structures before the ember fades.

## The idea

A Vanth (named after the Etruscan guide of passage) is a carrier. The city does not float by engineering. It stays in the sky only because it is remembered, and the ember is that memory. The cloud sea below is everything nobody carried.

- **Why the world exists:** to hold on to what would otherwise be forgotten. Every structure is a memory that someone refused to let fall.
- **Why you are here:** the ember is guttering. Someone has to carry it through the vessels to the Sanctum so the city lasts one more day.
- **The mystery:** who built this, who carried before you, and why you can't remember having done it already. Eight *echoes*, cold-light tablets hidden off the main line, each hold one line of the answer.
- **Storytelling:** nothing is told directly. There are no dialogue, enemies or weapons. Meaning comes from the architecture, the columns of light, the world losing colour as your ember dies, and the inscriptions.

The visual identity is a grey, cold, silent world with exactly one warm colour: your ember, the vessels and their columns.

## The loop

1. **Find the light.** The next vessel throws a pulsing column into the sky, visible from far away. The column is the only guide you get.
2. **Move before the ember dies.** The ember burns only while you move, so standing still to look around is free. Each leg has its own ember life.
   - As the ember fades, the world loses colour, the vignette closes in and your hand light dims.
   - If it runs out, you return to the last vessel.
3. **Light the vessel.** Reaching a vessel lights it, refills the ember and grades the leg:
   - **RADIANT**: under the par time.
   - **BRIGHT**: ember still above 30%.
   - **DIM**: anything else.
   - Best times per leg and per run are saved.
4. **Step off the line.** Echoes sit just off the optimal route: behind a wall, on a ledge you must walk off, at the peak of a well-timed kicker jump, beside the surf line on a fin, or on a fragment across a gap.
   - Each echo is saved permanently and makes the ember burn 5% longer on every future run.
   - Exploring makes speedrunning easier, and speedrunning teaches the routes you need to explore.
5. **The ending.** When the Sanctum is lit, the hovering monolith descends to receive the light, its seams ignite, and a closing text plays. The text changes once all eight echoes are found.
   - The results panel then folds away when you walk off, so you can keep exploring.
   - **R** begins a new run.

| Vessel | Leg | Movement tested |
|---|---|---|
| 0 The Threshold | (start) | – |
| 1 The Compression Hall | gallery and slide hall | run, slide under the gates |
| 2 The Plinth | broken causeway | jump fragment to fragment |
| 3 The First Fin | stepped climb and Fin 1 | climb, long surf |
| 4 The Sanctum | Fin 2 | surf, jump-off |

## Controls

| Action | Input |
|---|---|
| Move | W A S D |
| Look | Mouse |
| Jump / surf jump | Space (or mouse wheel) |
| Slide / crouch | Ctrl, C or Shift (hold while running) |
| Back to the last vessel (after the ending: new run) | R |
| Toggle speed HUD | F1 |
| Release cursor | Esc |

## Movement

Source-style movement with a collide-and-slide motor (`Assets/Parkour_Stage1_Movement/.../Scripts/Player`).

- **Run:** 13 m/s top speed, with snappy acceleration and stops.
- **Slide:** hold crouch above 7 m/s.
  - You get a boost to at most 22 m/s, with low friction, and slopes speed you up.
  - The body drops to 0.9 m so you fit under the 1.2 m gates.
- **Air strafe:** turn the mouse while holding A or D in the air to gain speed.
- **Surf (triangular fins):** the fins carry a `SurfSurface` component. While you ride one:
  - The part of gravity that pulls you down the face is halved, while the part that presses you into the face stays full, so you stay glued to it.
  - A gentle adhesion force keeps you on the face, and a forward boost carries you up to 32 m/s. That is about 2.5× running speed.
  - Contact uses a 0.6 m stick probe with a 0.15 s grace period, so small bumps don't drop you and the transitions on and off are smooth. The stick redirects your velocity along the face instead of cutting it.
  - Leaving the face (or jumping off it) restores normal gravity immediately.
  - **Surf jump:** press Space on a fin to kick off the face, then land back on it or launch to the next target.
  - Hold A or D toward the face and look along the fin.

All tuning lives in `Assets/Parkour/Settings/MovementSettings_Default.asset` (section *Surf Surfaces*) and on each fin's `SurfSurface` component.

## Collision fix (falling through geometry)

The fall-through was caused by the project's physics integration being set to **None** (`ProjectSettings/DynamicsManager.asset`, `m_CurrentBackendId`). With no physics backend, every collider query returned nothing, so the motor never found ground. The fix:

- **PhysX restored as the backend.** `Assets/Editor/VanthPhysicsGuard.cs` checks it on every editor load. It repairs the setting if it changes again (an editor restart is needed afterwards). It is also available as **VANTH > Check Physics Integration**.
- **Solid colliders.** Map blocks now use convex mesh colliders, so they are solid volumes rather than hollow shells.
- **Motor hardening.**
  - The motor depenetrates on every collision bump.
  - A tunnel guard (a segment test of the capsule centre each tick) reverts any move that would cross a solid face.
  - Stress test result: 400 runs, drops and slides at up to 120 m/s with zero tunnelling.

## Rebuilding the map

The whole map is generated from code, with no imported art:

- **VANTH > Build Suspended Map** (`Assets/Editor/VanthMapBuilder.cs` and `VanthMapBuilder.Relay.cs`) regenerates:
  - the scene
  - meshes, materials and prefabs in `Assets/VANTH_Map/`
  - the vessels, echoes and relay systems
- Edit the builder and run the menu again to change the layout.
- To use real CC0 concrete scans, drop ambientCG-style `*_Color` / `*_NormalGL` textures into `Assets/Art/Textures/External/` and rebuild.

## Repository layout

- `Assets/Editor/`: map, mesh, texture and physics-guard tools (editor-only).
- `Assets/Parkour_Stage1_Movement/`: player movement, motor, surf surfaces, camera and input.
- `Assets/Scripts/Relay/`: the game loop (`RelayRun`), HUD, vessels and echoes.
- `Assets/Scripts/Checkpoints/`: checkpoints and respawn.
- `Assets/Scenes/`: `VANTH_Suspended` (main), plus the older test scenes.
- `AgentScripts/`: editor automation for play-testing through the Unity pipeline CLI. It is kept outside `Assets/` so it is not compiled into the game.
  - `PlayTest.cs`: bots for run, slide, jump and surf.
  - `RelayBot.cs`: a full no-teleport playthrough of the relay.
  - `Stress.cs`: the collision stress test.
  - `EchoTest.cs`: checks that echoes have clearance and can be picked up.
  - `play.sh`: a reliable play-mode start.

Saved progress (echoes and best times) is stored in PlayerPrefs under `VANTH.*`.

`Library/`, `Temp/`, `Obj/`, `Build/`, `Logs/` and `UserSettings/` are git-ignored.
