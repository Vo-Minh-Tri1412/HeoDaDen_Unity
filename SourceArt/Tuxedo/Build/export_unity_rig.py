"""Export the skinned Unity rig from the source sculpt without exporting actions."""

import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector


rig = bpy.data.objects["TuxedoRig"]
meshes = [child for child in rig.children if child.type == "MESH"]
if len(meshes) != 3 or not all(mesh.data for mesh in meshes):
    raise RuntimeError("Expected the three Tuxedo skin meshes.")
if rig.animation_data and rig.animation_data.action:
    raise RuntimeError("Open the source in its unanimated rest pose before export.")

bpy.context.view_layer.objects.active = rig
rig.hide_set(False)
rig.data.pose_position = "POSE"
rest = {bone.name: bone.matrix_local.copy() for bone in rig.data.bones}

# The sculpt rests with its arms hanging down. Calibrate Unity against a
# horizontal upper arm and forearm on each side, carrying the hands with them.
for side, direction in (("Left", 1), ("Right", -1)):
    target = Vector((direction, 0, 0))
    for segment, child in (("Arm", "ForeArm"), ("ForeArm", "Hand")):
        bpy.context.view_layer.update()
        bone = rig.pose.bones[side + segment]
        extension = rig.pose.bones[side + child].head - bone.head
        swing = extension.rotation_difference(target).to_matrix().to_4x4()
        pivot = Matrix.Translation(bone.head)
        bone.matrix = pivot @ swing @ pivot.inverted() @ bone.matrix

bpy.context.view_layer.update()
deform = {bone.name: bone.matrix @ rest[bone.name].inverted() for bone in rig.pose.bones}
attached = {
    child.name: child.matrix_world.copy()
    for child in rig.children
    if child.parent_type == "BONE"
}

# Bake the calibration posture into the skin and each shape key. The
# remaining vertex groups, topology, UVs and bone names stay intact.
for mesh in meshes:
    mesh.hide_set(False)
    mesh.hide_viewport = False
    groups = mesh.vertex_groups
    keys = mesh.data.shape_keys
    for vertex in mesh.data.vertices:
        transform = Matrix(((0, 0, 0, 0),) * 4)
        total = 0.0
        for influence in vertex.groups:
            matrix = deform.get(groups[influence.group].name)
            if matrix is not None:
                transform += matrix * influence.weight
                total += influence.weight
        if total <= 0:
            raise RuntimeError(f"{mesh.name} vertex {vertex.index} has no bone influence.")
        transform *= 1 / total
        if keys:
            for key in keys.key_blocks:
                point = key.data[vertex.index]
                point.co = transform @ point.co
        vertex.co = transform @ vertex.co

bpy.ops.object.mode_set(mode="POSE")
bpy.ops.pose.armature_apply(selected=False)
bpy.ops.object.mode_set(mode="OBJECT")
bpy.context.view_layer.update()
for name, world in attached.items():
    bpy.data.objects[name].matrix_world = world

# Blender's +Y becomes Unity's +Z with this export. Put the skin and
# skeleton in that direction at the asset boundary, with the pivot at floor level.
facing = Matrix.Diagonal((-1, -1, 1, 1))
rig.data.transform(facing)
for mesh in meshes:
    mesh.data.transform(facing, shape_keys=True)
# Export FBX node transforms and skin bind matrices from the same rest pose.
for bone in rig.pose.bones:
    bone.matrix_basis = Matrix.Identity(4)
rig.data.pose_position = "REST"
bpy.context.view_layer.update()
for name, world in attached.items():
    bpy.data.objects[name].matrix_world = facing @ world

bpy.ops.object.select_all(action="DESELECT")
for obj in [rig, *meshes, *(bpy.data.objects[name] for name in attached)]:
    obj.hide_set(False)
    obj.select_set(True)

output = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
bpy.ops.export_scene.fbx(
    filepath=str(output),
    use_selection=True,
    apply_unit_scale=True,
    apply_scale_options="FBX_SCALE_UNITS",
    axis_forward="-Z",
    axis_up="Y",
    primary_bone_axis="Y",
    secondary_bone_axis="X",
    add_leaf_bones=False,
    bake_anim=False,
    use_mesh_modifiers=False,
)
