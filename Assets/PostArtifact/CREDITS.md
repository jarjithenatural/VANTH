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

## Made for this project (Blender, procedural)

Cabinets (Sta_MCC), doors and door plates (Sta_Door), walls and services (Sta_Shell, Sta_Parts), galvanised steel (Sta_Galv),
wear, streak, peel and crack maps, lettering and stencils (Sta_Labels, Sta_Stencil).
