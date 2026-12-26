"""Run in a factory-startup Blender process with FBX_TEST set to a fresh .fbx path."""
import os
from pathlib import Path

import bpy

target = Path(os.environ["FBX_TEST"])
if target.exists() or target.suffix.lower() != ".fbx":
    raise ValueError("Choose a new .fbx fixture path")
target.parent.mkdir(parents=True, exist_ok=True)
scene = bpy.context.scene
scene.frame_start, scene.frame_end = 1, 30
cube = bpy.data.objects["Cube"]
cube.keyframe_insert(data_path="location", frame=1)
cube.location.x = 2.0
cube.keyframe_insert(data_path="location", frame=30)
bpy.ops.export_scene.fbx(
    filepath=str(target), object_types={"MESH"}, bake_anim=True, bake_anim_use_all_actions=False,
    bake_anim_use_nla_strips=False
)
