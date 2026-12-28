# Research facility: sources and licences

Every outside file here is CC0 1.0 (public domain: may be used, changed and sold without naming anybody). Names are given anyway.
Licence pages: polyhaven.com/license and docs.ambientcg.com/license. Downloaded on 28 December 2026.
Checksums and exact addresses of all files are kept in `Blender Graphics/cc0_facility/SOURCES_AND_CHECKSUMS.txt` (not in the public repository).

## Models from Poly Haven (polyhaven.com/a/<name>)

| Name | Author | Textures | Used for |
|---|---|---|---|
| industrial_microscope | Lukas Walzer | 4K | microscope on the first bench |
| chemistry_set | Jiří Ptáček | 2K (made smaller from 4K) | tripod, clamp stand, tube stand, vials, dropper |
| industrial_storage_cart | Jule Bielitz | 2K (made smaller from 4K) | cart |
| worn_metal_rack | Luca B | 2K (made smaller from 4K) | racks |
| industrial_pastic_container | Galo Benivegna | 2K | plastic crates |
| medical_box | Ulan Cabanilla | 2K | first-aid box |
| binder_notebook | DaDrood | 2K | binders |
| bunsen_burner | BKS | 2K | burner |
| industrial_caged_sconce | Ulan Cabanilla | 2K | caged lamp over the entrance |

The models were cut into single parts, given simpler versions for the distance, and repacked. Their pictures were not enlarged.

## Surfaces

| Name | Source and author | Used for |
|---|---|---|
| smooth_concrete_floor (4K) | Poly Haven, Dimitrios Savva | floor |
| long_white_tiles (4K) | Poly Haven, Sergej Majboroda (photographs), Jenelle van Heerden (processing) | wall tiles |
| white_plaster_02 (2K, made smaller from 4K) | Poly Haven, Rob Tuytel | ceiling |
| PaintedPlaster017 (4K) | ambientCG | upper walls |
| Metal009 (4K) | ambientCG | brushed steel, inside the baked machine pictures |

## Own work

| What | How |
|---|---|
| Room, ducts, pipes, cable trays | `ArtSource/Blender/Facility/fac_room.py` |
| Fume cupboards, benches, shelves, stools, gas cylinders, shower, doors, lamps, incubator, bench centrifuge, balance, hotplates, bottles, glassware | `fac_sets.py`, baked by `fac_hero.py` at 4096 x 4096 |
| All labels, signs, scales and notes (`Fac_Labels`) | drawn by `fac_labels.py`. Names and texts are invented. Set with fonts that come with Windows; only the finished picture is in the project |

## Used again from this project

Wear, streak and paint pictures, concrete and galvanized surfaces (Memory Station); footsteps (`Assets/Audio/MemoryStation/CREDITS.md`); ventilation, room and refrigerator sounds (`Assets/HealthOffice/Audio`, calculated, own work).

## Downloaded but not in the project

| Name | Why |
|---|---|
| vintage_spacecraft_instrument | carries Russian handwriting and Cyrillic plates |
| propane_tank | carries a company's logo |
| modular_industrial_pipes_01, modular_electric_cables, modular_airduct_circular_01, Metal038 | kept for the later sections |

# The Plant (`Assets/Facility/Plant`)

Everything from outside is CC0 1.0 here too. Each licence was read on the page of the asset itself and on polyhaven.com/license, docs.ambientcg.com/license and the archive.org page of the collection.

## Models

| Name and page | Author | Textures | Used for |
|---|---|---|---|
| Overhead Crane, polyhaven.com/a/overhead_crane | Timothy3D | 2K | crane bridge, winch and hook |
| Mounted Fluorescent Lights, polyhaven.com/a/mounted_fluorescent_lights | Ulan Cabanilla | 2K (made smaller from 4K) | tubes |
| Industrial Caged Sconce, polyhaven.com/a/industrial_caged_sconce | Ulan Cabanilla | 2K | lamp in the pit |

## Surfaces

| Name and page | Author | Size in the project | Used for |
|---|---|---|---|
| concrete_layers_02, polyhaven.com/a/concrete_layers_02 | Rob Tuytel | 4K | walls of the hall |
| concrete_wall_008, polyhaven.com/a/concrete_wall_008 | Dario Barresi, Charlotte Baglioni | 4K | pit, gallery, ceilings |
| painted_worn_brick, polyhaven.com/a/painted_worn_brick | Dimitrios Savva | 4K | workshop |
| metal_plate, polyhaven.com/a/metal_plate | Rob Tuytel | 2K for half a metre (made smaller from 4K) | steps, platform, trench covers |
| rubber_tiles, polyhaven.com/a/rubber_tiles | Amal Kumar | 2K for one metre (made smaller from 4K) | switch room floor |
| Metal032, ambientcg.com/a/Metal032 | ambientCG | 2K (made smaller from 4K) | brushed metal |
| Metal041A, ambientcg.com/a/Metal041A | ambientCG | 2K (made smaller from 4K) | cast and worn iron |

## Sounds

`Pla_*.wav` are cut, layered and shaped by `ArtSource/Audio/Facility/plant_sfx.py`. The recordings in them come from the University of Southern California and Sunset Editorial collections on the
Internet Archive, given to the public domain (CC0 1.0): archive.org/details/ + Red_Library_Metal, Red_Library_Machines_2, Red_Library_Doors, SSE_Library_AIR, SSE_Library_CHAINS, SSE_Library_DOORS,
SSE_Library_ELECTRICITY, SSE_Library_MACHINES, SSE_Library_METAL, SSE_Library_MOTORS, SSE_Library_WATER.

| Recording | In |
|---|---|
| Rattling chains; Jail door squeak; Metal Clangs and Hollow Hits; Metal Thump | chain, shutter, clamp, doors, the blow |
| Large Metal Squeak; Sliding metal scrapes; Banging Metal Pipe | valve wheel, clamp screw, iron bar, fan, distant door |
| Steam or air hissing; Steam blasts; Air nozzle; Gentle river or stream | drain, line, trapped air, draught |
| Electrical arcing; Huge hissing electric sparks | earth fault, relay |
| Vari-Speed Motor; Engine room turbines; Loud exhaust fan in large interior space; Machine Constant High-Speed; Large Factory Machines; Generator building | blower, bearings, air, room tones |
| Short door latch; Locked Door; Shaking prison cell door; Sliding Metal Door Closes | switches, handles, latches |

## Own work

| What | How |
|---|---|
| Hall, side rooms, blower, ducts, tanks, pipes, platform, stairs, cage, lift | `ArtSource/Blender/Facility/plant_room.py`, `plant_mach.py`, `plant_steel.py` |
| Motor, starter, clamp, switch cabinets, console, valves, levers, shutters, doors | `plant_sets.py`, baked by `plant_hero.py` at 4096 x 4096 |
| All plates, scales, cards and notes (`Pla_Labels`, 4096 x 4096) | drawn by `plant_labels.py`; names and texts are invented |

Used again from this project: tools, barrels, boxes, battery lamps (Underground), footsteps, lift sounds, tube sounds, the robot arm.
