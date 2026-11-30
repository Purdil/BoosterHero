"""Transfer the vendor Idle to the flight rig, including neutral hair tracks.
Run after create_animation.py and create_landing.py. No game scene changes.
"""
import bpy
import json
from pathlib import Path
from mathutils import Vector, Quaternion

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
bpy.ops.wm.open_mainfile(filepath=str(HERE / 'Character_Female_2_Flight.blend'))
scene = bpy.context.scene
rig = next(o for o in scene.objects if o.type == 'ARMATURE')
mesh = next(o for o in scene.objects if o.type == 'MESH')
if bpy.data.actions.get('Idle'):
    if rig.animation_data.action == bpy.data.actions['Idle']:
        rig.animation_data.action = None
    bpy.data.actions.remove(bpy.data.actions['Idle'])
old_objects, old_actions = set(bpy.data.objects), set(bpy.data.actions)
source = ROOT / 'Assets/_Project/_Graphics/_Asset.Cube World/Cube World - Aug 2023/Characters/FBX/Character_Female_2.fbx'
bpy.ops.import_scene.fbx(filepath=str(source))
vendor = next(o for o in bpy.data.objects if o not in old_objects and o.type == 'ARMATURE')
vendor.animation_data.action = next(a for a in bpy.data.actions if a not in old_actions and a.name.endswith('|Idle'))
start, end = map(int, vendor.animation_data.action.frame_range)
samples = {}
for frame in range(start, end + 1):
    scene.frame_set(frame)
    samples[frame] = {b.name: (b.location.copy(), b.rotation_quaternion.copy(), b.scale.copy()) for b in vendor.pose.bones}
for obj in set(bpy.data.objects) - old_objects:
    bpy.data.objects.remove(obj, do_unlink=True)
for action in set(bpy.data.actions) - old_actions:
    bpy.data.actions.remove(action)
action = bpy.data.actions.new('Idle')
action.use_fake_user = True
rig.animation_data.action = action
for frame, pose in samples.items():
    for bone in rig.pose.bones:
        location, rotation, scale = pose.get(bone.name, (Vector((0,0,0)), Quaternion(), Vector((1,1,1))))
        bone.location, bone.rotation_quaternion, bone.scale = location, rotation, scale
        for path in ('location', 'rotation_quaternion', 'scale'):
            bone.keyframe_insert(data_path=path, frame=frame, group=bone.name)
scene.render.fps = 30
scene.frame_start, scene.frame_end = start, end
scene.frame_set(start)
bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True)
mesh.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(filepath=str(ROOT / 'Assets/_Project/_Graphics/PlayerAnimation/Character_Female_2_Flight.fbx'),
    use_selection=True, object_types={'ARMATURE','MESH'}, add_leaf_bones=False,
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
    bake_anim_simplify_factor=0, bake_anim_force_startend_keying=True, axis_forward='-Z', axis_up='Y', path_mode='AUTO')
bpy.ops.wm.save_as_mainfile(filepath=str(HERE / 'Character_Female_2_Flight.blend'))
report = json.loads((HERE / 'AnimationReport.json').read_text(encoding='utf-8'))
report['actions'] = ['Idle','Move','Fall','Landing']
report['idle'] = {'frames':[start,end], 'seconds':(end-start)/30, 'source':'vendor Idle', 'loop':True}
(HERE / 'AnimationReport.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print('IDLE_TRANSFERRED', report['idle'])
