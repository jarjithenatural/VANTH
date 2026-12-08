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

- **Main menu:** Begin (or **Continue** and **Begin anew** once a passage is in progress), Settings, Language, Exit. Mouse, W/S or arrow keys and Enter all work, and so does a gamepad (d-pad or left stick, A to select, B to go back).
- **Settings:** mouse sensitivity (0.3 to 8, same scale as CS/Source sensitivity) and language. Both apply immediately and are saved.
- **Language:** English or Georgian (ქართული). Every piece of text in the game is translated, and switching is live.
- **Pause:** Esc during play opens Resume, Settings, Language and Leave to the title.
- **Continue:** the game saves the last vessel you lit. Continue places you there.

### The questions

The first time a passage begins, the title sinks into darkness and nine short questions about the life that was are asked, one at a time, each with three answers. The menu music falls back to a distant murmur. When the last answer is given, one closing line ("That is what remains.") fades in and out, and the dark lifts into the introduction.

- **Input:** W/S or arrows, Enter or Space to answer, Esc to go back one question (from the first question, back to the title). Gamepad: d-pad or left stick, A to answer, B to go back. The mouse can hover and click.
- **What is kept:** the chosen answers and three hidden measures, **Curiosity**, **Regret** and **Fear**. Each answer carries a weight for each measure; the totals are saved raw and normalized to 0..1 (total ÷ the largest total the questions allow). They are never shown to the player. Read them from code through `VanthProfile` (`Curiosity`, `Regret`, `Fear`, `AnswerFor(id)`, `Completed`).
- **Saved:** in PlayerPrefs under `VANTH.Profile.*`, so the questions are asked once. Later passages go straight to the introduction. To ask again: **VANTH ▸ Questionnaire ▸ Forget Saved Answers**, or tick `askEveryNewPassage` on the Questionnaire component.
- **Editing the questions:** everything is in `Assets/Data/VANTH_Questions.asset` (**VANTH ▸ Questionnaire ▸ Select Content**). Add, remove or reorder questions and answers, change the English and Georgian text or the weights, all in the Inspector. Any number of questions and answers works. Keep each question's `id` when rewording it: saved answers refer to it. **Reset Content To Defaults** restores the original set; rebuilding the map never overwrites the asset.
- **Code:** `Questionnaire` (screen, timing, input), `QuestionSet` (content asset), `VanthProfile` (scoring and saving), `VanthInput` (keyboard and gamepad menu input shared with `GameFlow`). `GameFlow.BeginJourney` runs the questionnaire before `IntroSequence` when `Questionnaire.ShouldAsk` is true.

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

A monumental dark keep stands left of the route, about 1.1 km from the start and 0.4 to 0.5 km from the fins and the Sanctum. It is visible from the menu and from most of the passage, and dominates the skyline from the fins onward. Its sealed gate holds one vertical seam of amber light: it wakes when the Sanctum is lit and flares when you reach the gate. A broken causeway reaches from the gate toward the route; the approach (below) bridges its gaps.

You can reach the gate but not go inside. The forecourt in front of the doors and the causeway are open. The keep has no interior and its doors are solid. Two invisible sealed boxes (`SealedVolume`) cover the keep (everything behind the doors, at any height) and the podium below the terrace. Entering either returns you to your checkpoint, whatever your speed.

## The approach to the citadel

From the Sanctum the map continues west and south to the citadel's gate. It keeps the same materials, light, fog and clouds as the first half. Difficulty rises along the way, and every route has been completed by an input-only bot (`AgentScripts/RouteBot.cs`).

- **9 The Narrows.** A 3 m bridge with two low yokes: slide under them.
- **10 The Court (vessel 5).** Three ways on:
  - **A, the Low Gallery.** A slide ramp leads into a roofed gallery with three 1.2 m beams. A 14 m gap waits at its mouth: a running jump falls short, a slide carries you over. Then stepping stones, the narrow Ward passage under a sheer slab, and a lift up 19 m.
  - **B, the High Blades.** A 3.6 m wall-jump chimney leads to a 1.4 m high line, then the Cleft: a 20 m gap between two walls, crossed by kicking from wall to wall. Rising beams follow. It is faster than A but harder.
  - **C, the Overlook.** A dead end. Two narrow spans lead to a platform with an unlit basin and a tall stele, facing the citadel. Return the way you came.
- **14 The Hinge (vessel 6).**
- **15 The Drift.** Unstable stones that sink and tilt under you, then a ferry across the gulf between the Ward and the citadel's podium, then more stones, some sliding as you stand.
- **16 The Cairn.** Three ways on:
  - **The Spur.** A dead end: a bridge built toward the gate that breaks off, pointing at it.
  - **The Low Way.** Stepping stones, then a long bridge with two low slabs to slide under.
  - **The Stack.** A tower climb: 17 spiral steps, a wall-jump chimney to the top, then a high walkway down.
- **20 The Junction.** The Low Way and the Stack meet here.
- **21 The Last Bridge.** Two spans with low slabs.
- **22 The Last Landing (vessel 7).**
- **23 The broken causeway.** Unstable stones, a lift, and stones across the causeway's old gaps. It leads to the gate forecourt: **The Sealed Gate (vessel 8)**, the end of the passage.

There are no arrows: light, the vessel columns and the citadel itself show the way. The citadel is hidden behind the Ward and the Court's masses, then grows from the Hinge onward until it fills the view at the Last Landing.

A small line in the top-left corner, *Find your way to the Citadel.*, stays visible throughout play until the passage ends.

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
5. **The Sanctum.** When the Sanctum is lit, the hovering monolith descends to receive the light and its seams ignite. Far away, the citadel's gate seam answers and the way to it opens. The amber light waits here until you move again.
6. **The ending (for now).** At the sealed gate the seam flares under your hand and a closing text plays: the way inside is not yet open. The text changes once all eight echoes are found.
   - The results panel then folds away when you walk off, so you can keep exploring.
   - After the ending, a fall (or the seal) returns you to the gate. **R** begins a new run.

| Vessel | Leg | Movement tested |
|---|---|---|
| 0 The Threshold | (start) | – |
| 1 The Compression Hall | gallery and slide hall | run, slide under the gates |
| 2 The Plinth | broken causeway | jump fragment to fragment |
| 3 The First Fin | stepped climb and Fin 1 | climb, long surf |
| 4 The Sanctum | Fin 2 | surf, jump-off |
| 5 The Court | the Narrows | slide under yokes, narrow bridge |
| 6 The Hinge | Low Gallery, High Blades (or the Overlook dead end) | slide, momentum gap, wall-jump climb, wall kicks, lift |
| 7 The Last Landing | the Drift, then the Low Way or the Stack (or the Spur dead end) | unstable stones, ferry, slide bridge, tower climb |
| 8 The Sealed Gate | the broken causeway | unstable stones, lift, precise gaps |

## Controls

| Action | Input |
|---|---|
| Move | W A S D |
| Look | Mouse |
| Jump / surf jump | Space (or mouse wheel) |
| Slide / crouch | Ctrl, C or Shift (hold while running) |
| Back to the last vessel (after the ending: new run) | R |
| Toggle speed HUD | F1 |
| Pause menu | Esc (gamepad: Start) |
| Skip the introduction | hold Space or Enter (gamepad: hold A) |
| Answer a question | Up/Down, then Enter (gamepad: d-pad or stick, then A; B goes back) |

## Movement

Source-style movement with a collide-and-slide motor (`Assets/Parkour_Stage1_Movement/.../Scripts/Player`).

- **Run:** 13 m/s top speed, with snappy acceleration and stops.
- **Slide:** hold crouch above 7 m/s.
  - The slide keeps your running speed and builds up over 0.18 s to +6 m/s (13 → about 19 m/s; at most 24), with low friction, and slopes speed you up. The boost recharges after 0.9 s, so slide, stand, slide again carries speed down a long passage.
  - The body drops to 0.9 m so you fit under the 1.2 m gates.
  - Jump straight out of a slide: you keep the slide's speed.
- **Wall jump:** in the air, press jump next to a wall.
  - You are pushed away from the wall at 6.5 m/s, upward at 8 m/s, and 2 m/s in the direction you are steering along it. Your speed along the wall is kept.
  - For 0.35 s afterwards your air control is stronger, so you can line up the next wall.
  - Chain between different walls freely. The same wall cannot be used twice in a row (anything within 35° of the last wall counts as the same), and there is a 0.2 s cooldown between kicks. Landing resets both.
  - Only near-vertical faces count: floors, ceilings and surf fins don't.
- **Moving platforms** (`MovingPlatform`): lifts and the ferry carry you, and jumping off one keeps its motion. Unstable stones dip when you land, sink and tilt toward your weight, sometimes slide while you stand on them, and settle when you leave.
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

## Environment art

The look is ethereal monolithic brutalism: cold blue-grey light, desaturated, with the amber seam as the only warm note. **VANTH > Apply Environment Art** (`Assets/Editor/VanthEnvironmentArt.cs` and `VanthEnvironmentArt.Structures.cs`) applies it to the open scene. **Build Suspended Map** also runs it. The pass adds no colliders and moves nothing that is played on.

- **Light and grade:**
  - a cool soft sun, trilight ambient, denser blue-grey fog and a cooler sky and cloud palette;
  - the post-processing profile `VANTH_Suspended_Post` with white balance, desaturation, split toning, restrained bloom, a vignette and neutral tonemapping.
- **Concrete:** generated detail maps in `Assets/Art/Textures/Concrete/` (`VANTH_Panels_Detail`, `VANTH_Panels_DetailNormal`).
  - They add 2.4 × 1.2 m formwork panels, recessed joints, tie holes, pour tone, stains and edge wear on top of the existing concrete materials.
  - The albedo detail is imported linear, because URP multiplies it ×2.
- **Far field:** a scene root, `EnvironmentArt`, holds the architectural kit, placed outside the route corridor.
  - The kit: endless pillars, rising and hanging monoliths, inverted ziggurats, cantilevers, bridges and gates to nowhere, and stele clusters.
  - Placement is seeded and rejects any piece that would touch a playable collider or block the line of sight from a checkpoint to the citadel gate.
  - The pieces are static, cast no shadows and share a handful of materials.
- **No z-fighting:** wherever two opaque pieces share a face plane and overlap (floor seams, walls flush with facades, stacked steps), the smaller one gets its own copy of its render mesh with that face pulled in a few millimetres. Colliders and shared meshes are untouched. The copies are in `Assets/Art/Models/Generated/Deflicker/`. **VANTH > Environment > Report Z-Fighting** lists any that remain.
- **Atmosphere:** soft volumetric light shafts (`Assets/Art/Atmosphere/LightShaft.shader`, additive and fog-aware) and drifting air motes that follow the active camera (`FollowActiveCamera`).

### Blender kit

The megastructure meshes are made in Blender and exported as FBX to `Assets/Art/Models/Megastructures/` (`VM_*.fbx`, 54–216 faces each). The sources live outside `Assets/`, in `ArtSource/Blender/`:

- `vanth_megastructures.py`: builds every piece and exports it.
- `VANTH_Megastructures.blend`: the saved scene.

To regenerate the kit, run Blender headless, then run **Apply Environment Art** again:

```
blender -b --factory-startup --python ArtSource/Blender/vanth_megastructures.py
```

## Rebuilding the map

The whole map is generated from code. The only imported art is the Blender megastructure kit:

- **VANTH > Build Suspended Map** (`Assets/Editor/VanthMapBuilder.cs`, `VanthMapBuilder.Relay.cs`, `VanthMapBuilder.Citadel.cs` and `VanthMapBuilder.Approach.cs`) regenerates:
  - the scene
  - meshes, materials and prefabs in `Assets/VANTH_Map/`
  - the vessels, echoes and relay systems
  - the citadel, the menu/intro flow, audio and font slots
- Edit the builder and run the menu again to change the layout.
- To use real CC0 concrete scans, drop ambientCG-style `*_Color` / `*_NormalGL` textures into `Assets/Art/Textures/External/` and rebuild.

## Repository layout

- `Assets/Editor/`: map, mesh, texture, environment-art and physics-guard tools (editor-only).
- `Assets/Art/`: the concrete detail textures, the light-shaft shader and the megastructure models (`Models/Megastructures`, plus generated meshes in `Models/Generated`).
- `ArtSource/Blender/`: Blender sources for the megastructure kit (outside `Assets/`, not imported).
- `Assets/Parkour_Stage1_Movement/`: player movement, motor, surf surfaces, camera and input.
- `Assets/Scripts/Flow/`: menu, introduction and pause (`GameFlow`), the opening questions (`Questionnaire`, `QuestionSet`, `VanthProfile`), keyboard and gamepad menu input (`VanthInput`), strings and settings (`Loc`), fonts (`VanthType`), audio (`VanthAudio`) and the held amber light (`AmberHeld`).
- `Assets/Data/VANTH_Questions.asset`: the questionnaire content (editable in the Inspector).
- `Assets/Scripts/Relay/`: the game loop (`RelayRun`), HUD, vessels and echoes.
- `Assets/Audio/Music/`: music tracks.
- `Assets/Scripts/Checkpoints/`: checkpoints, respawn and the citadel seal (`SealedVolume`).
- `Assets/Scenes/`: `VANTH_Suspended` (main), plus the older test scenes.
- `AgentScripts/`: editor automation for play-testing through the Unity pipeline CLI. It is kept outside `Assets/` so it is not compiled into the game.
  - `PlayTest.cs`: bots for run, slide, jump and surf.
  - `RelayBot.cs`: a full no-teleport playthrough of the relay up to the Sanctum.
  - `RouteBot.cs`: drives every route of the approach (`ApproachCourse`), including dead ends and the way back. It runs, slides, wall-jumps, kicks across the Cleft and rides the platforms. Pass `chain = true` to play the routes back to back with the relay live.
  - `ApproachChecks.cs`: wall-jump rules, slide build-up, platform carry, unstable stones and the seal.
  - `cycle.sh`: recompile, rebuild the map and start a run.
  - `Stress.cs`: the collision stress test.
  - `EchoTest.cs`: checks that echoes have clearance and can be picked up.
  - `FlowTest.cs`: menu, settings, language, glyph coverage, intro, sensitivity, pause, persistence and citadel tests, plus the questionnaire (`Questions`, `QuestionsPersist` after a Play Mode restart, `QuestionGlyphs`, `PadMenu`; keyboard and gamepad presses are simulated through the Input System). The game now starts in the menu, so run `FlowTest.QuickPlay` before the gameplay bots.
  - `play.sh`: a reliable play-mode start.
  - `ArtShots.cs` and `art_cycle.sh`: apply the art pass, then photograph every checkpoint from the player camera and report draw calls and triangles.

Saved progress (echoes, best times, the last vessel lit), settings (language, sensitivity) and the questionnaire answers are stored in PlayerPrefs under `VANTH.*`.

`Library/`, `Temp/`, `Obj/`, `Build/`, `Logs/` and `UserSettings/` are git-ignored.
