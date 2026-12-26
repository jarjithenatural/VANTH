# Memory Station: sources and licences

Everything downloaded for the station is CC0 1.0 (public domain: commercial use and modification allowed, no attribution
required, no further restrictions). Licence pages: https://docs.ambientcg.com/license/ and https://polyhaven.com/license.
Converted by the scripts in `ArtSource/Blender/PostArtifact/`.

## Surfaces

| Project file (`Station/Textures`) | Source | URL | Changes |
|---|---|---|---|
| Sta_Wall_* | ambientCG Concrete044D | https://ambientcg.com/view?id=Concrete044D | brightness evened out, masks packed |
| Sta_Leak_A / B / C | ambientCG Leaking001, Leaking003, Leaking005 | https://ambientcg.com/view?id=Leaking001 (003, 005) | half size, edges faded, colour and opacity joined |
| Sta_Floor_* | Poly Haven concrete_floor_worn_001 | https://polyhaven.com/a/concrete_floor_worn_001 | brightness evened out, masks packed |
| Sta_Tank_* (the two pressure tanks) | ambientCG Metal046B, Metal053C | https://ambientcg.com/view?id=Metal046B (Metal053C) | small parts only: patches in the shine, rust; welds, grain, scratches, heat tint and dirt are made by `station_tanks.py` |
| Sta_Water, Sta_Water_Film | made for VANTH by `station_textures.py` (section `water`) | none | waves, light net, oil film, dust and bubbles, all calculated |
| (end walls) | Threshold's own Thr4K_BoardFormed, used read-only | see `Assets/Threshold/Textures/4K/CREDITS.md` | none |

## Props (`Station/Models/Prop_*.fbx`, `Station/Textures/Sta_P_*`)

All from Poly Haven. Maps reduced to 2K or 1K and masks packed.

| Project model | Poly Haven asset | URL |
|---|---|---|
| Prop_Cart | industrial_storage_cart | https://polyhaven.com/a/industrial_storage_cart |
| Prop_Extinguisher | korean_fire_extinguisher_01 (lettering replaced by the station's own) | https://polyhaven.com/a/korean_fire_extinguisher_01 |
| Prop_Stool | metal_stool_01 | https://polyhaven.com/a/metal_stool_01 |
| Prop_CardBox | cardboard_box_01 | https://polyhaven.com/a/cardboard_box_01 |
| Prop_UtilityBox1 | utility_box_01 | https://polyhaven.com/a/utility_box_01 |
| Prop_UtilityBox2 | utility_box_02 | https://polyhaven.com/a/utility_box_02 |
| Prop_Rack | worn_metal_rack | https://polyhaven.com/a/worn_metal_rack |
| Prop_Broom | plastic_broom | https://polyhaven.com/a/plastic_broom |
| Prop_Clipboard | clipboard | https://polyhaven.com/a/clipboard |
| Prop_Camera | security_camera_01 | https://polyhaven.com/a/security_camera_01 |
| Prop_Toolbox | metal_toolbox | https://polyhaven.com/a/metal_toolbox |
| Prop_WetSign | WetFloorSign_01 | https://polyhaven.com/a/WetFloorSign_01 |
| Prop_Wrench | pipe_wrench | https://polyhaven.com/a/pipe_wrench |
| Prop_Desk | metal_office_desk | https://polyhaven.com/a/metal_office_desk |
| Prop_DeskLamp | desk_lamp_arm_01 | https://polyhaven.com/a/desk_lamp_arm_01 |
| Prop_ToolChest | metal_tool_chest | https://polyhaven.com/a/metal_tool_chest |
| Prop_Vice | bench_vice_01 | https://polyhaven.com/a/bench_vice_01 |
| Prop_Hammer | cross_pein_hammer | https://polyhaven.com/a/cross_pein_hammer |
| Prop_OilCan | small_oil_can_01 | https://polyhaven.com/a/small_oil_can_01 |
| Prop_DrillPress | old_drill_press | https://polyhaven.com/a/old_drill_press |
| Prop_Crate | old_military_crate | https://polyhaven.com/a/old_military_crate |
| Prop_Bin | metal_trash_can (one of its two cans) | https://polyhaven.com/a/metal_trash_can |
| Prop_Thermos | modified_thermos | https://polyhaven.com/a/modified_thermos |
| Prop_Meter | retro_multimeter | https://polyhaven.com/a/retro_multimeter |
| Prop_Pens | stationery_supplies (parts laid out anew) | https://polyhaven.com/a/stationery_supplies |
| Prop_WallLamp | industrial_wall_lamp | https://polyhaven.com/a/industrial_wall_lamp |
| Prop_HandTruck | hand_truck | https://polyhaven.com/a/hand_truck |
| Prop_Hacksaw | rusted_hacksaw | https://polyhaven.com/a/rusted_hacksaw |
| Prop_OilTin | oil_tin | https://polyhaven.com/a/oil_tin |
| Prop_Stapler | vintage_stapler | https://polyhaven.com/a/vintage_stapler |
| Prop_Wrench2 | adjustable_wrench | https://polyhaven.com/a/adjustable_wrench |
| Prop_Barrel | barrel_03 | https://polyhaven.com/a/barrel_03 |
| Prop_Compressor | old_military_compressor | https://polyhaven.com/a/old_military_compressor |
| Prop_Ladder | ladder_sectioned_01 | https://polyhaven.com/a/ladder_sectioned_01 |
| Prop_ToolCart | tool_cart | https://polyhaven.com/a/tool_cart |
| Prop_Jerrycan | plastic_jerrycan | https://polyhaven.com/a/plastic_jerrycan |
| Prop_Wrench3 | combination_wrench | https://polyhaven.com/a/combination_wrench |
| Prop_Screwdriver | screwdriver | https://polyhaven.com/a/screwdriver |
| Prop_PowerBox | power_box_01 | https://polyhaven.com/a/power_box_01 |
| Prop_FireAlarm | fire_alarm | https://polyhaven.com/a/fire_alarm |

## Made for this project (Blender, procedural)

Cabinets (Sta_MCC), doors and door plates (Sta_Door), walls and services (Sta_Shell, Sta_Parts), galvanised steel (Sta_Galv),
wear, streak, peel and crack maps, lettering and stencils (Sta_Labels, Sta_Stencil).

The power chain and Room 380, each a 4K set with its own maps, modelled, weathered and baked by `station_hero.py` and its parts:
Sta_Twin (drive between the two tanks), Sta_Stand (control stand, transfer switch, control desk), Sta_Gen (motor generator set),
Sta_Lift (service lift), Sta_Work (shelves, files, binders, papers, cabinets, benches, terminal, office walls). Sta_Paper: every gauge,
label, document and screen, drawn by `station_paper.py`. Sta_Extra: conduits, stairs, chain-link fence (Sta_Chain), hoist, battery lamps.

## The television in Room 380 (`Broadcast`, Sta_TV)

The channel "Civic 9", its logo, maps, headlines, script, melody and the television itself are made for this project
(`ArtSource/Broadcast`, `ArtSource/Blender/PostArtifact/station_tv.py`). Nobody in the film is a real person.

| Part | Source | Licence, notes |
|---|---|---|
| Newsreader (1 picture, 2 clips), 6 news photographs | generated with Higgsfield (Soul 2.0; MiniMax Hailuo 2.3 Fast), free registration credits, 2026-12-26; cropped, retouched and re-timed | Terms of use, section 4.4, read 2026-12-26: commercial use of outputs is not restricted. Some third-party pages say it needs a paid plan. AI-generated: a store that asks about AI content has to be told |
| Voice | Kokoro-82M, voice bf_emma, run on this PC | Apache 2.0, https://huggingface.co/onnx-community/Kokoro-82M-v1.0-ONNX. AI-generated |
| Lettering in the film | Inter (the copy that comes with Blender) | SIL Open Font License 1.1 |
