# VANTH

*The amber light must not die.*

VANTH is a first-person movement game in Unity 6. You are a soul after death, wandering the firmament: a world of floating brutalist concrete suspended above an endless sea of cloud. Somewhere inside a dark citadel lies the last threshold; cross it and you may leave the firmament and finally rest. You hold one amber light, the last warm thing you have, and you carry it from one column of light to the next by running, sliding, jumping and surfing before it fades.

## The idea

A Vanth (named after the Etruscan guide of souls) is a carrier. You are carrying yourself.

- **Who you are:** a soul whose life ended without rest. You do not remember how many times you have walked this path.
- **What you want:** to reach the final threshold inside the citadel and depart from the firmament.
- **What you must protect:** the amber light. If it dies, you fall, and the falling does not end.
- **The mystery:** who raised the citadel, who walked before you, and why the path feels familiar. Eight *echoes*, cold-light tablets hidden off the main line, each hold one line of the answer.
- **Storytelling:** nothing is told directly beyond the short introduction. There are no dialogue, enemies, monsters or weapons. Meaning comes from the architecture, the columns of light, the world losing colour as your light dies, and the inscriptions.

The visual identity is a grey, cold, silent world with exactly one warm colour: your amber light, the vessels and their columns, and the single seam of light in the citadel's sealed gate.

## Menu, settings and language

The game opens on a slow, drifting view of the firmament with the citadel's lit gate on the skyline, and the menu music playing.

- **Main menu:** Begin (or **Continue** and **Begin anew** once a passage is in progress), Settings, Language, Exit. Mouse, W/S or arrow keys and Enter all work.
- **Settings:** mouse sensitivity (0.3 to 8, same scale as CS/Source sensitivity) and language. Both apply immediately and are saved.
- **Language:** English or Georgian (ქართული). Every piece of text in the game is translated, and switching is live.
- **Pause:** Esc during play opens Resume, Settings, Language and Leave to the title.
- **Continue:** the game saves the last vessel you lit. Continue places you there.

### The introduction

Beginning a passage plays a short text over the world while the camera descends from the overlook into the soul's eyes. The amber light ignites in your hand at the line about it. Hold Space or Enter to skip.

> There was a life. It ended. Rest did not come.  
> Now you wander the firmament: stone suspended above an endless sea of cloud.  
> Somewhere within the dark citadel lies the last threshold. Cross it, and you may leave the firmament at last, and rest.  
> You hold one amber light. It is the last warm thing you have.  
> If it dies, you fall, and the falling does not end.  
> Keep it burning.  

> სიცოცხლე დასრულდა. განსვენება კი არ დამდგარა.  
> ახლა ცის მყარზე დაეხეტები — ქვაზე, რომელიც ღრუბელთა უკიდეგანო ზღვის თავზე ჰკიდია.  
> სადღაც, ბნელ ციტადელში, უკანასკნელი ზღურბლია. გადალახე იგი — და ბოლოს და ბოლოს დატოვებ ცის მყარს და განისვენებ.  
> ხელთ გიპყრია ერთი ქარვისფერი ნათელი. ეს უკანასკნელი სითბოა, რაც დაგრჩა.  
> თუ ის ჩაქრება, დაეცემი — და ამ ვარდნას დასასრული არ ექნება.  
> დაიცავი მისი ალი.  

### Fonts (assign before release)

Fonts are set on the **VanthType** component (Systems object in `VANTH_Suspended`): `latinDisplay`, `latinText`, `georgianDisplay`, `georgianText`. The Georgian slots need fonts that contain the Georgian block (U+10D0–U+10FF).

While a slot is empty, an installed Windows font is borrowed at runtime as a development stand-in (Bahnschrift, Georgia, Sylfaen). Those fonts are not shipped with the game, so assign licensed fonts to all four slots before making a build. Georgian text is never upper-cased, because upper-case Georgian (Mtavruli) is missing from most fonts.

### Audio

`VanthAudio` (Systems/Audio) has two music slots, `menuMusic` and `gameplayMusic`. Wind, a low drone and the interface tones are generated in code, so the game has its own sound even with no music assigned.

| Slot | Track | Licence |
|---|---|---|
| Menu | “Godspeed (ambient mix)” by Soularflair, [Free Music Archive](https://freemusicarchive.org/music/Soularflair/cc-by-free-to-use-for-anything-1/godspeed-ambient-mix-ambient-soundtrack-experimental/) | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/): credit required, shown in the menu footer |
| Gameplay | (empty: generated wind and drone only) | |

### The citadel

A monumental dark keep stands left of the route, about 1.1 km from the start and 0.4 to 0.5 km from the fins and the Sanctum. It is visible from the menu and from most of the passage, and dominates the skyline from the fins onward. Its sealed gate holds one vertical seam of amber light, which brightens when the passage ends. A broken causeway reaches from the gate toward the route and stops in the air.

The citadel cannot be entered yet. It has no interior, the gate doors are solid, its nearest surface is more than 100 m from any route geometry, and an invisible sealed volume (`SealedVolume`) returns the player to their checkpoint if they ever reach its airspace.

## The loop

1. **Find the light.** The next vessel throws a pulsing column into the sky, visible from far away. The column is the only guide you get.
2. **Move before the light dies.** The amber light burns only while you move, so standing still to look around is free. Each leg has its own light.
   - As the light fades, the world loses colour, the vignette closes in and your hand light dims.
   - If it runs out, you return to the last vessel.
3. **Light the vessel.** Reaching a vessel lights it, refills the light and grades the leg:
   - **RADIANT**: under the par time.
   - **BRIGHT**: light still above 30%.
   - **DIM**: anything else.
   - Best times per leg and per run are saved.
4. **Step off the line.** Echoes sit just off the optimal route: behind a wall, on a ledge you must walk off, at the peak of a well-timed kicker jump, beside the surf line on a fin, or on a fragment across a gap.
   - Each echo is saved permanently and makes the light burn 5% longer on every future run.
   - Exploring makes speedrunning easier, and speedrunning teaches the routes you need to explore.
5. **The ending (for now).** When the Sanctum is lit, the hovering monolith descends to receive the light, its seams ignite, the citadel's gate seam answers, and a closing text plays: the way inside is not yet open. The text changes once all eight echoes are found.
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
| Pause menu | Esc |
| Skip the introduction | hold Space or Enter |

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

- **VANTH > Build Suspended Map** (`Assets/Editor/VanthMapBuilder.cs`, `VanthMapBuilder.Relay.cs` and `VanthMapBuilder.Citadel.cs`) regenerates:
  - the scene
  - meshes, materials and prefabs in `Assets/VANTH_Map/`
  - the vessels, echoes and relay systems
  - the citadel, the menu/intro flow, audio and font slots
- Edit the builder and run the menu again to change the layout.
- To use real CC0 concrete scans, drop ambientCG-style `*_Color` / `*_NormalGL` textures into `Assets/Art/Textures/External/` and rebuild.

## Repository layout

- `Assets/Editor/`: map, mesh, texture and physics-guard tools (editor-only).
- `Assets/Parkour_Stage1_Movement/`: player movement, motor, surf surfaces, camera and input.
- `Assets/Scripts/Flow/`: menu, introduction and pause (`GameFlow`), strings and settings (`Loc`), fonts (`VanthType`), audio (`VanthAudio`) and the held amber light (`AmberHeld`).
- `Assets/Scripts/Relay/`: the game loop (`RelayRun`), HUD, vessels and echoes.
- `Assets/Audio/Music/`: music tracks.
- `Assets/Scripts/Checkpoints/`: checkpoints, respawn and the citadel seal (`SealedVolume`).
- `Assets/Scenes/`: `VANTH_Suspended` (main), plus the older test scenes.
- `AgentScripts/`: editor automation for play-testing through the Unity pipeline CLI. It is kept outside `Assets/` so it is not compiled into the game.
  - `PlayTest.cs`: bots for run, slide, jump and surf.
  - `RelayBot.cs`: a full no-teleport playthrough of the relay.
  - `Stress.cs`: the collision stress test.
  - `EchoTest.cs`: checks that echoes have clearance and can be picked up.
  - `FlowTest.cs`: menu, settings, language, glyph coverage, intro, sensitivity, pause, persistence and citadel tests. The game now starts in the menu, so run `FlowTest.QuickPlay` before the gameplay bots.
  - `play.sh`: a reliable play-mode start.

Saved progress (echoes, best times, the last vessel lit) and settings (language, sensitivity) are stored in PlayerPrefs under `VANTH.*`.

`Library/`, `Temp/`, `Obj/`, `Build/`, `Logs/` and `UserSettings/` are git-ignored.
