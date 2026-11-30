"""Add a 0.3s Landing action to the existing Move/Fall Blender source.

Run after create_animation.py. This preserves both flight actions and samples
the vendor Idle pose for the landing endpoint. No game scene/runtime edits.
"""
import bpy
import math
import json
from pathlib import Path
from mathutils import Vector, Quaternion

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
SOURCE = ROOT / 'Assets/_Project/_Graphics/_Asset.Cube World/Cube World - Aug 2023'
FBX = ROOT / 'Assets/_Project/_Graphics/PlayerAnimation/Character_Female_2_Flight.fbx'
bpy.ops.wm.open_mainfile(filepath=str(HERE / 'Character_Female_2_Flight.blend'))
scene = bpy.context.scene
rig = next(o for o in scene.objects if o.type == 'ARMATURE')
mesh = next(o for o in scene.objects if o.type == 'MESH')
if bpy.data.actions.get('Landing'):
    if rig.animation_data.action == bpy.data.actions['Landing']:
        rig.animation_data.action = None
    bpy.data.actions.remove(bpy.data.actions['Landing'])

def snapshot(armature):
    return {b.name: (b.location.copy(), b.rotation_quaternion.copy(), b.scale.copy()) for b in armature.pose.bones}

rig.animation_data.action = bpy.data.actions['Fall']
scene.frame_set(1)
incoming = snapshot(rig)
old_objects, old_actions = set(bpy.data.objects), set(bpy.data.actions)
bpy.ops.import_scene.fbx(filepath=str(SOURCE / 'Characters/FBX/Character_Female_2.fbx'))
vendor = next(o for o in bpy.data.objects if o not in old_objects and o.type == 'ARMATURE')
vendor.animation_data.action = next(a for a in bpy.data.actions if a not in old_actions and a.name.endswith('|Idle'))
scene.frame_set(1)
idle = snapshot(vendor)
ankles = {s: vendor.pose.bones['LowerLeg.' + s].tail.copy() for s in ('L', 'R')}
for obj in set(bpy.data.objects) - old_objects:
    bpy.data.objects.remove(obj, do_unlink=True)
for action in set(bpy.data.actions) - old_actions:
    bpy.data.actions.remove(action)
for name in ('Hair.L', 'Hair.R', 'Hair.Fringe'):
    idle[name] = (Vector((0, 0, 0)), Quaternion(), Vector((1, 1, 1)))
# Keep the gameplay root fixed, including tiny source-import numerical offsets.
idle['Root'] = tuple(v.copy() for v in incoming['Root'])

def clone(pose):
    return {n: [v.copy() for v in data] for n, data in pose.items()}

def extra_world(pose, name, axis, angle):
    rest = rig.data.bones[name].matrix_local.to_quaternion()
    delta = rest.inverted() @ Quaternion(axis, math.radians(angle)) @ rest
    pose[name][1].rotate(delta)

impact = clone(idle)
rest_body = rig.data.bones['Body'].matrix_local.to_quaternion()
impact['Body'][0] += rest_body.inverted() @ Vector((0, 0, -.055))
extra_world(impact, 'Torso', (1, 0, 0), 5)
extra_world(impact, 'Head', (1, 0, 0), 3)
for side, sign in [('L', 1), ('R', -1)]:
    # Leave arms slightly open while taking the impact.
    impact['UpperArm.' + side] = tuple(v.copy() for v in incoming['UpperArm.' + side])
    extra_world(impact, 'UpperArm.' + side, (0, 1, 0), sign * 6)
    extra_world(impact, 'Hair.' + side, (0, 1, 0), -sign * 3)
extra_world(impact, 'Hair.Fringe', (1, 0, 0), 3)
# One uninterrupted recovery avoids the old pause at frame 6.
keys = [(1, incoming), (3, impact), (10, idle)]

action = bpy.data.actions.new('Landing')
action.use_fake_user = True
action['duration_seconds'] = .3
action['loop'] = False
action['description'] = 'Contact -> brief compression -> recover to vendor Idle start pose. Fixed root and planted ankles.'
rig.animation_data.action = action

def align_bone(bone, target):
    head = bone.head.copy()
    rotation = (bone.tail - head).rotation_difference(target - head)
    matrix = rotation.to_matrix().to_4x4() @ bone.matrix
    matrix.translation = head
    bone.matrix = matrix
    bpy.context.view_layer.update()

def plant_leg(side):
    upper, lower = rig.pose.bones['UpperLeg.' + side], rig.pose.bones['LowerLeg.' + side]
    hip, ankle = upper.head.copy(), ankles[side]
    delta = ankle - hip
    distance = delta.length
    direction = delta.normalized()
    length1, length2 = upper.bone.length, lower.bone.length
    along = (length1 * length1 - length2 * length2 + distance * distance) / (2 * distance)
    height = math.sqrt(max(0, length1 * length1 - along * along))
    forward = Vector((0, -1, 0))
    forward = (forward - direction * forward.dot(direction)).normalized()
    knee = hip + direction * along + forward * height
    align_bone(upper, knee)
    align_bone(lower, ankle)

ankle_errors = []
for frame in range(1, 11):
    left, right = next((a, b) for a, b in zip(keys, keys[1:]) if a[0] <= frame <= b[0])
    t = (frame - left[0]) / (right[0] - left[0])
    t = t * t * t * (t * (t * 6 - 15) + 10)
    for bone in rig.pose.bones:
        start, end = left[1][bone.name], right[1][bone.name]
        bone.location = start[0].lerp(end[0], t)
        bone.rotation_quaternion = start[1].slerp(end[1], t)
        bone.scale = start[2].lerp(end[2], t)
    bpy.context.view_layer.update()
    if frame < 10:
        original_legs = {name: snapshot(rig)[name] for name in
            ('UpperLeg.L', 'LowerLeg.L', 'UpperLeg.R', 'LowerLeg.R')}
        for side in ('L', 'R'):
            plant_leg(side)
        # Ease out the analytic IK correction before the vendor Idle pose.
        # This also removes any residual twist change on the final sample.
        release = max(0., min(1., (frame - 6) / 4))
        release = release * release * (3 - 2 * release)
        for name, (location, rotation, scale) in original_legs.items():
            bone = rig.pose.bones[name]
            bone.location = bone.location.lerp(location, release)
            bone.rotation_quaternion = bone.rotation_quaternion.slerp(rotation, release)
            bone.scale = bone.scale.lerp(scale, release)
        bpy.context.view_layer.update()
    ankle_errors.extend((rig.pose.bones['LowerLeg.' + side].tail - ankles[side]).length for side in ('L', 'R'))
    for bone in rig.pose.bones:
        for path in ('location', 'rotation_quaternion', 'scale'):
            bone.keyframe_insert(data_path=path, frame=frame, group=bone.name)

# Linear baked samples prevent Bezier overshoot between contact and recovery.
slot = action.slots[0]
for layer in action.layers:
    for strip in layer.strips:
        for curve in strip.channelbag(slot).fcurves:
            for key in curve.keyframe_points:
                key.interpolation = 'LINEAR'
scene.render.fps = 30
scene.frame_start, scene.frame_end = 1, 10
scene.timeline_markers.clear()
for frame, name in [(1, 'Contact'), (3, 'Impact'), (6, 'Recover'), (10, 'Idle pose')]:
    scene.timeline_markers.new(name, frame=frame)
scene.frame_set(1)
bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True)
mesh.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(filepath=str(FBX), use_selection=True, object_types={'ARMATURE', 'MESH'},
    add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True,
    bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0,
    bake_anim_force_startend_keying=True, axis_forward='-Z', axis_up='Y', path_mode='AUTO')
scene.render.threads_mode = 'AUTO'
scene.cycles.samples = 8
scene.cycles.use_denoising = True
scene.render.use_persistent_data = True
bpy.ops.wm.save_as_mainfile(filepath=str(HERE / 'Character_Female_2_Flight.blend'))
report = json.loads((HERE / 'AnimationReport.json').read_text(encoding='utf-8'))
report['actions'] = [name for name in ('Idle', 'Move', 'Fall', 'Landing') if name in bpy.data.actions]
report['landing'] = {'frames':[1,10], 'seconds':.3, 'loop':False, 'peak_impact_frame':3,
    'idle_endpoint':'vendor Idle frame 1', 'maximum_ankle_error':max(ankle_errors),
    'compression_m':.055, 'recovery':'single quintic ease with gradual IK release'}
(HERE / 'AnimationReport.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
print('LANDING_AUTHORED', json.dumps(report['landing']), flush=True)
frames = HERE / 'PreviewFrames'
frames.mkdir(exist_ok=True)
for frame in range(1, 11):
    scene.frame_set(frame)
    scene.render.filepath = str(frames / f'Landing_{frame:02}.png')
    bpy.ops.render.render(write_still=True)
print('LANDING_COMPLETE', flush=True)
if bpy.data.actions.get('Idle'):
    # Show the actual continuation, rather than freezing the landing endpoint.
    for index in range(1, 23):
        if index <= 10:
            rig.animation_data.action = bpy.data.actions['Landing']
            scene.frame_set(index)
        else:
            rig.animation_data.action = bpy.data.actions['Idle']
            scene.frame_set(index - 9)
        scene.render.filepath = str(frames / f'LandingToIdle_{index:02}.png')
        bpy.ops.render.render(write_still=True)
