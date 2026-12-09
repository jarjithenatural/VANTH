"""
VANTH - the Threshold's stalker, pass 2: the rig and the export.

Run after vanth_stalker.py has built Stalker_Game (same Blender session, or headless:
    blender -b --factory-startup --python ArtSource/Blender/Threshold/vanth_stalker.py \
            --python ArtSource/Blender/Threshold/vanth_stalker_rig.py)

The armature has the joints the Unity StalkerBody drives, with the same names: Hips, Spine, Chest, Neck, Head,
Shoulder/UpperArm/ForeArm/Hand and Thigh/Shin/Foot, L and R. Each joint sits where the sculpt bends (elbow knot,
knee knot, wrist, ankle). The game mesh is skinned to it with automatic (heat) weights and exported as FBX.

Unity reads only three things from the FBX: the skinned mesh, its bone weights and where each joint is. The builder
makes its own joints there (plain transforms, rest rotation zero, which is what StalkerBody expects) and binds the
mesh to them, so Blender's bone rolls and axes never reach the game.

Blender is Z-up and the creature faces -Y; Unity flips X on import, so the creature's left (Unity -X) is
Blender +X. The L/R names below follow Unity.
"""
import os
import bpy
from mathutils import Vector

PROJECT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
OUT = os.path.join(PROJECT, "Assets", "Art", "Models", "Threshold")
COLL = "VANTH_Stalker"


def joints():
    """(name, head, tail, parent) in Blender space."""
    j = [("Hips", (0, 0, 1.82), (0, 0, 1.92), None),
         ("Spine", (0, 0, 1.92), (0, 0.0, 2.40), "Hips"),
         ("Chest", (0, 0.0, 2.40), (0, -0.10, 2.75), "Spine"),
         ("Neck", (0, -0.10, 2.75), (0, -0.215, 3.03), "Chest"),
         ("Head", (0, -0.215, 3.03), (0, -0.49, 3.36), "Neck")]
    for s, side in ((1, "L"), (-1, "R")):          # Blender +X is the creature's left once in Unity
        j += [(f"Shoulder{side}", (s * 0.11, -0.08, 2.69), (s * 0.25, -0.055, 2.60), "Chest"),
              (f"UpperArm{side}", (s * 0.25, -0.055, 2.60), (s * 0.305, 0.0, 1.79), f"Shoulder{side}"),
              (f"ForeArm{side}", (s * 0.305, 0.0, 1.79), (s * 0.336, -0.046, 0.85), f"UpperArm{side}"),
              (f"Hand{side}", (s * 0.336, -0.046, 0.85), (s * 0.338, -0.06, 0.43), f"ForeArm{side}"),
              (f"Thigh{side}", (s * 0.13, 0.0, 1.75), (s * 0.142, -0.035, 0.93), "Hips"),
              (f"Shin{side}", (s * 0.142, -0.035, 0.93), (s * 0.147, 0.03, 0.10), f"Thigh{side}"),
              (f"Foot{side}", (s * 0.147, 0.03, 0.10), (s * 0.152, -0.27, 0.013), f"Shin{side}")]
    return j


def build_armature(coll):
    for n in ("Stalker_Rig",):
        if n in bpy.data.objects:
            bpy.data.objects.remove(bpy.data.objects[n], do_unlink=True)
    arm = bpy.data.armatures.new("Stalker_Rig")
    ob = bpy.data.objects.new("Stalker_Rig", arm)
    coll.objects.link(ob)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode="EDIT")
    made = {}
    for name, h, t, parent in joints():
        b = arm.edit_bones.new(name)
        b.head, b.tail = Vector(h), Vector(t)
        if parent:
            b.parent = made[parent]
            b.use_connect = (made[parent].tail - b.head).length < 1e-4 and not name.startswith("Shoulder")
        made[name] = b
    bpy.ops.object.mode_set(mode="OBJECT")
    return ob


def skin(mesh_ob, rig):
    mesh_ob.location = (0, 0, 0)
    mesh_ob.vertex_groups.clear()
    for m in list(mesh_ob.modifiers):
        mesh_ob.modifiers.remove(m)
    bpy.ops.object.select_all(action="DESELECT")
    mesh_ob.select_set(True)
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.parent_set(type="ARMATURE_AUTO")
    # every vertex must follow some bone; count the ones heat weighting left loose
    loose = sum(1 for v in mesh_ob.data.vertices if not any(g.weight > 1e-4 for g in v.groups))
    return loose


def unwrap(mesh_ob):
    """UVs for the skin texture (the voxel remesh leaves none): a smart projection, islands packed tight."""
    if mesh_ob.data.uv_layers:
        return
    bpy.ops.object.select_all(action="DESELECT")
    mesh_ob.select_set(True)
    bpy.context.view_layer.objects.active = mesh_ob
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=0.004, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode="OBJECT")


def export(mesh_ob, rig):
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, "VT_Stalker.fbx")
    bpy.ops.object.select_all(action="DESELECT")
    mesh_ob.select_set(True)
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"MESH", "ARMATURE"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        mesh_smooth_type="FACE", use_mesh_modifiers=False, add_leaf_bones=False,
        use_armature_deform_only=True, armature_nodetype="NULL", bake_anim=False)
    return path


def main():
    coll = bpy.data.collections[COLL]
    game = bpy.data.objects["Stalker_Game"]
    rig = build_armature(coll)
    unwrap(game)
    loose = skin(game, rig)
    path = export(game, rig)
    return {"bones": len(rig.data.bones), "loose_verts": loose, "fbx": path,
            "groups": len(game.vertex_groups), "verts": len(game.data.vertices)}


if __name__ == "__main__":
    print("VANTH_STALKER_RIG", main())
