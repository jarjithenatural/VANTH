# VANTH art asset register

This file lists every model, material and texture exported from Blender into `Assets/Art/`: its size, materials, pivot and intended use. Asset production only writes inside `Assets/Art/` and `ArtSource/`. It never edits scripts, scenes, prefabs or gameplay systems. Wiring the assets into the game is the Unity session's job; each kit has *Integration notes* for it.

## Conventions

| Topic | Rule |
|---|---|
| Units | Metres. 1 Blender unit = 1 Unity unit. The FBX imports at scale 1 with no root rotation. |
| Axes | Blender Z up becomes Unity Y up. Blender Y (depth) becomes Unity Z. Export settings: forward `-Z`, up `Y`, *Apply Transform* (baked), *FBX Units Scale*. |
| Pivots | Ground-standing props have their pivot at the bottom centre. Floating or spinning props have it at their visual centre. Each asset below states its pivot. |
| Names | `V<kit>_<Thing>[_<Part>]`: `VM_` megastructures, `VC_` citadel, `VR_` relay (vessels and echoes). Materials are `M_<kit>_<Name>`. Textures are `<Model>_<Map>`. |
| Topology (HD kits) | Shells merged with an exact boolean, so each mesh is one clean, closed surface with no buried faces. Hard edges get a 2–3-segment chamfer with hardened (weighted) normals, so they catch light like real cast edges. Meshes are triangulated before baking, so the normal maps match Unity exactly. |
| Normals and tangents | Custom normals are exported in the FBX (import mode *Import*). Unity calculates Mikk tangents, the same space Blender bakes in. |
| UVs (HD kits) | Each model has a unique, non-overlapping unwrap (UV0) for its own baked texture set, packed with a padding margin of 12 px. |
| Materials (HD kits) | One URP material per model, so each model is one draw call. Surfaces are procedural in Blender (Cycles) and baked to PBR maps. |
| Texture maps | `_BaseColor` (sRGB albedo); `_Normal` (tangent space, OpenGL +Y, imported as *Normal map*); `_Mask` (R metallic, G ambient occlusion, A smoothness, linear), which feeds both `_MetallicGlossMap` and `_OcclusionMap`; `_Emission` (sRGB) where a model glows. |
| Close-up detail | A shared, seamless micro-detail pair (`VR_MicroDetail_Albedo` and `VR_MicroDetail_Normal`, one tile = 0.5 m) is layered through URP's detail maps. It adds pores and grain when the player stands next to a prop, where the unique bake alone would look soft. |
| Colliders | Never in the meshes. Use simple box colliders in Unity. |
| GUIDs | Derived from the asset path. Re-exporting rewrites meshes, materials and textures in place, so every reference in scenes and prefabs survives. |
| Sources | Blender sources and build scripts live in `ArtSource/Blender/` (outside `Assets/`, not imported). |

---

## Relay kit (`VR_`): vessels and echoes (HD)

Production models for the two gameplay props that `VanthMapBuilder.Relay.cs` still builds from placeholder boxes. Each model keeps its placeholder's envelope and key heights, so it drops in without moving anything that is played on.

### Look

- **Vessel pedestal:** board-formed, weathered brutalist concrete. It has tonal blotches, exposed aggregate, horizontal formwork lines, rain streaks, hairline cracks, small air pits, grime in recesses, ground dirt rising from the base, and pale chipped edges.
- **Vessel cradle:** old wrought iron, blackened, with rust blooming in the crevices and around the rivets, and edges worn bright.
- **Vessel core:** a faceted crystal whose map holds bright fracture veins and a hot heart inside a darker, clouded body.
- **Echo:** worn dark basalt with a fine mineral speckle. The inscription is carved into the face and glows cold from inside the cuts.

### Sources (`ArtSource/Blender/Relay/`)

| File | Purpose |
|---|---|
| `VANTH_RelayKit_HD.blend` | Editable source: the three models with their procedural materials, in the collection `VR_Relay_HD`. |
| `relay_hd_geometry.py` | Builds the meshes. |
| `relay_hd_materials.py` | Builds the procedural materials. Every channel is exposed on a node named `CH_*`. |
| `relay_hd_bake.py` | Bakes the materials to PBR maps. |
| `relay_hd_export.py` | Writes the FBX files, URP materials, micro-detail textures and every `.meta`. |
| `relay_hd_build.py` | Runs all four steps above in order. |
| `Source/VR_EchoGlyphs.png` | The inscription used by the Echo material (a bake input; Unity does not import it). |
| `VR_RelayKit_HD_unity.png`, `VR_RelayKit_HD_closeup.png` | Renders from the Unity editor. |
| `VR_RelayKit_HD_blender.png` | Render from Blender (Cycles). |

To rebuild, open the `.blend` in Blender 5.3 and run `relay_hd_build.py` from the Text Editor, or run it headless:

```
"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b ArtSource/Blender/Relay/VANTH_RelayKit_HD.blend --python ArtSource/Blender/Relay/relay_hd_build.py
```

### Models (`Assets/Art/Models/Relay/`)

| Asset | Size in Unity (X × Y × Z, m) | Pivot | Tris | Material | Intended use |
|---|---|---|---|---|---|
| `VR_Vessel_Body.fbx` | 3.20 × 3.01 × 3.20 | Ground centre (Y = 0) | 10,378 | `M_VR_Vessel` | The vessel's stone pedestal and iron cradle. Replaces the placeholder `Base`, `Stem` and `Basin` blocks. |
| `VR_Vessel_Core.fbx` | 0.44 × 1.46 × 0.39 (Y from 0.018 to 1.479) | Axis base (Y = 0) | 108 | `M_VR_VesselCore` | The ember crystal. Replaces the placeholder `Core` block. Place it at local Y = 2.15 under the vessel root. |
| `VR_Echo_Tablet.fbx` | 0.62 × 1.11 × 0.22 (Y from −0.58 to +0.53) | Tablet centre | 1,048 | `M_VR_Echo` | The inscribed Echo tablet. Replaces the placeholder `Tablet` and `Cap` under `Echo_N/Visual`. |

Most of the vessel body's triangles are in its chamfers and its 16 rivets. The vessel is a hero prop with nine instances on the route, so the budget is deliberate.

**Key heights on `VR_Vessel_Body`** (local Y, metres):

| Part | Height |
|---|---|
| Ground slab (3.2 m) | 0 – 0.30 |
| Shadow reveal and step (2.7 m) | 0.30 – 0.60 |
| Tapered stem (1.5 m wide at the base, 1.16 m at the top), with four corner pilasters | 0.60 – 1.62 |
| Collar with iron band | 1.60 – 1.80 |
| Drip moulding (2.68 m) | 1.80 – 1.86 |
| Basin floor | 1.83 – 1.97 |
| Basin rim (inner well 2.16 m square) | top at 2.15 |
| Iron claws | rise from riveted foot plates on the rim corners to a square iron ring at 2.95 around the core |

**Envelope against the placeholders:**

- The vessel's footprint (3.2 × 3.2 m), basin rim (2.15 m), core position (from about 2.17 to 3.63 m) and light-column start (4.2 m) are all unchanged.
- The Echo frame is the same 0.5 × 0.9 × 0.14 m slab as before. The Echo adds a stepped cap and a 0.13 m tapered foot.

### Materials (`Assets/Art/Materials/Relay/`)

| Material | Shader | Maps | Settings | Notes |
|---|---|---|---|---|
| `M_VR_Vessel` | URP/Lit | `VR_Vessel_Body_BaseColor`, `_Normal`, `_Mask` (metallic, AO, smoothness); detail `VR_MicroDetail_*` at tiling 21.83 (= 0.5 m) | Metallic and smoothness from the mask; normal 1.0; detail normal 0.45; occlusion 1.0 | Concrete and iron in one texture set. The iron is metallic through the mask; its rust is not. |
| `M_VR_VesselCore` | URP/Unlit | `_BaseMap` = `VR_Vessel_Core_Emission` | `_BaseColor` amber (editor preview only) | `Vessel.cs` drives `_BaseColor` through a MaterialPropertyBlock (dormant, pulsing or lit), so the veins brighten and dim with the light. |
| `M_VR_Echo` | URP/Lit | `VR_Echo_Tablet_BaseColor`, `_Normal`, `_Mask`, `_Emission`; detail `VR_MicroDetail_*` at tiling 3.71 | Emission colour 1.35 (HDR multiplier on the map); detail normal 0.35 | The stone is lit by the scene; only the carved glyphs and their soft halo glow. |

### Textures (`Assets/Art/Textures/Relay/`)

| Texture | Size | Colour space and type | Content |
|---|---|---|---|
| `VR_Vessel_Body_BaseColor.png` | 2048² | sRGB | Concrete and iron albedo with the weathering baked in. |
| `VR_Vessel_Body_Normal.png` | 2048² | Normal map | Pores, pits, cracks, formwork seams, chips, rust flakes, hammered iron. |
| `VR_Vessel_Body_Mask.png` | 2048² | Linear | R metallic, G AO (floor 0.25), A smoothness. |
| `VR_Vessel_Core_Emission.png` | 512² | sRGB | Crystal veins, clouding and heart (neutral warm, tinted at runtime). |
| `VR_Echo_Tablet_BaseColor.png` | 1024² | sRGB | Basalt, worn edges and the pale stone inside the carved strokes. |
| `VR_Echo_Tablet_Normal.png` | 1024² | Normal map | Carved glyphs, stone grain, speckle. |
| `VR_Echo_Tablet_Mask.png` | 1024² | Linear | R metallic (0), G AO, A smoothness (polished stone, rough cuts). |
| `VR_Echo_Tablet_Emission.png` | 1024² | sRGB | Glyph glow and halo; the rest is black. |
| `VR_MicroDetail_Albedo.png` | 512² tile | sRGB, centred on grey 128 | Shared close-up grain (×2 detail blend). |
| `VR_MicroDetail_Normal.png` | 512² tile | Normal map | Shared close-up pores and air holes. Seamless. |

### Integration notes for the Unity session

These steps are for the Unity session to carry out; asset production did not make them.

1. **Vessel.** Under `Vessel_N`, replace the `Base`, `Stem` and `Basin` blocks with one `VR_Vessel_Body` at local (0, 0, 0).
   - Keep the placeholders' box colliders, or add boxes sized 3.2 × 0.6 × 3.2, 1.5 × 1.2 × 1.5 and 2.6 × 0.35 × 2.6 at the old heights.
   - The iron cradle needs no collider.
2. **Vessel core.** Replace `Core` with `VR_Vessel_Core` at local (0, 2.15, 0), and assign its MeshRenderer to `Vessel.core`.
   - Clear its static flags, as the builder does for the placeholder.
   - Turn off shadow casting on it.
3. **Echo.** Under `Echo_N/Visual`, replace `Tablet` and `Cap` with one `VR_Echo_Tablet` at local (0, 0, 0).
   - `Echo.cs` spins, bobs and scales `Visual`, so it needs no changes.
   - Clear its static flags, turn off shadow casting, and add no collider (pickup is by radius).
4. **Look in play.** The materials are physically based, so they look best with the scene's existing tonemapping and bloom. The core's veins and the Echo's glyphs are meant to bloom.
