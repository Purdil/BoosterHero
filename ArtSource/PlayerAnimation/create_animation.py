"""Author the existing Female_2 character's Move/Fall clips in Blender.

Run: blender --background --python ArtSource/PlayerAnimation/create_animation.py
The source vendor FBX and game scene are never modified.
"""
import bpy
import math
import json
from pathlib import Path
from mathutils import Vector, Quaternion

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
OUT = ROOT / 'Assets/_Project/_Graphics/PlayerAnimation'
SOURCE = ROOT / 'Assets/_Project/_Graphics/_Asset.Cube World/Cube World - Aug 2023'
OUT.mkdir(parents=True, exist_ok=True)
(HERE / 'PreviewFrames').mkdir(exist_ok=True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.fbx(filepath=str(SOURCE / 'Characters/FBX/Character_Female_2.fbx'))
rig = next(o for o in bpy.context.scene.objects if o.type == 'ARMATURE')
mesh = next(o for o in bpy.context.scene.objects if o.type == 'MESH')
rig.animation_data_clear()
for a in list(bpy.data.actions):
    bpy.data.actions.remove(a)
for b in rig.pose.bones:
    b.rotation_mode = 'QUATERNION'
    b.rotation_quaternion = (1, 0, 0, 0)
    b.location = (0, 0, 0)
    b.scale = (1, 1, 1)

# Preserve original skinning. Only the disconnected ponytails and the lower
# ends of the hair shell get new weights; face/eyes/brows retain Head weights.
adj = {v.index: set() for v in mesh.data.vertices}
for edge in mesh.data.edges:
    a, b = edge.vertices
    adj[a].add(b)
    adj[b].add(a)
components, seen = [], set()
for v in mesh.data.vertices:
    if v.index in seen:
        continue
    stack, comp = [v.index], {v.index}
    while stack:
        for n in adj[stack.pop()]:
            if n not in comp:
                comp.add(n)
                stack.append(n)
    seen.update(comp)
    components.append(comp)

bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='EDIT')
hair_specs = {
    'Hair.L': ((.64, .22, 2.42), (1.42, .30, 2.42)),
    'Hair.R': ((-.64, .22, 2.42), (-1.42, .30, 2.42)),
    'Hair.Fringe': ((0, -.38, 1.92), (0, -.38, 1.34)),
}
for name, (head, tail) in hair_specs.items():
    bone = rig.data.edit_bones.new(name)
    bone.head, bone.tail = head, tail
    bone.parent = rig.data.edit_bones['Head']
bpy.ops.object.mode_set(mode='OBJECT')
assigned = {}
for name in hair_specs:
    group = mesh.vertex_groups.new(name=name)
    count = 0
    for comp in components:
        coords = [mesh.data.vertices[i].co for i in comp]
        center_x = sum(v.x for v in coords) / len(coords)
        pony = len(comp) == 352 and ((center_x > .5 and name == 'Hair.L') or (center_x < -.5 and name == 'Hair.R'))
        shell = len(comp) == 864 and name == 'Hair.Fringe'
        if not pony and not shell:
            continue
        for i in comp:
            co = mesh.data.vertices[i].co
            weight = min(1., max(0., (abs(co.x) - .63) / .48)) if pony else min(.85, max(0., (1.86 - co.z) / .55))
            if weight <= 0:
                continue
            for old in list(mesh.data.vertices[i].groups):
                mesh.vertex_groups[old.group].add([i], old.weight * (1 - weight), 'REPLACE')
            group.add([i], weight, 'REPLACE')
            count += 1
    assigned[name] = count
assert all(assigned.values()), assigned
for vertex in mesh.data.vertices:
    weights = [(g.group, g.weight) for g in vertex.groups]
    total = sum(weight for _, weight in weights)
    if total > 0:
        for index, weight in weights:
            mesh.vertex_groups[index].add([vertex.index], weight / total, 'REPLACE')

def rotate_world(name, degrees):
    bone = rig.pose.bones[name]
    rest = bone.bone.matrix_local.to_quaternion()
    q = Quaternion((1, 0, 0), math.radians(degrees[0])) @ Quaternion((0, 1, 0), math.radians(degrees[1])) @ Quaternion((0, 0, 1), math.radians(degrees[2]))
    bone.rotation_quaternion = rest.inverted() @ q @ rest

scene = bpy.context.scene
scene.render.fps = 30
scene.frame_start, scene.frame_end = 1, 41
for clip in ('Move', 'Fall'):
    action = bpy.data.actions.new(clip)
    action.use_fake_user = True
    rig.animation_data_create()
    rig.animation_data.action = action
    for f in range(1, 42):
        phase = (f - 1) / 40 * math.tau
        sway = math.sin(phase)
        follow = math.sin(phase - .65)
        for b in rig.pose.bones:
            b.rotation_quaternion = (1, 0, 0, 0)
            b.location = (0, 0, 0)
        if clip == 'Move':
            rotations = {
                'Hips': (-3 + sway, 0, 0), 'Torso': (-4, 0, .8 * sway),
                'Head': (-5 + .8 * follow, 0, -.7 * sway),
                'UpperArm.L': (-4, 79 + 1.2 * sway, -4),
                'UpperArm.R': (-4, -79 + 1.2 * sway, 4),
                'LowerArm.L': (0, 3, 0), 'LowerArm.R': (0, -3, 0),
                'UpperLeg.L': (-5 + 1.5 * sway, -2, 0),
                'UpperLeg.R': (-2 - 1.5 * sway, 2, 0),
                'LowerLeg.L': (7, 0, 0), 'LowerLeg.R': (4, 0, 0),
                'Hair.L': (1.5 * follow, 8 + 3 * follow, 1.5 * sway),
                'Hair.R': (-1.5 * follow, -8 - 3 * follow, -1.5 * sway),
                'Hair.Fringe': (-5 + 2.3 * follow, 0, .6 * sway),
            }
        else:
            rotations = {
                'Hips': (5 + 1.5 * sway, 0, 0), 'Torso': (5, 0, 1.2 * sway),
                'Head': (7 + follow, 0, -sway),
                'UpperArm.L': (-12, 25 + 3 * sway, 0),
                'UpperArm.R': (-12, -25 + 3 * sway, 0),
                'LowerArm.L': (-9, -12, 0), 'LowerArm.R': (-9, 12, 0),
                'UpperLeg.L': (-14 + 2 * sway, -5, 0),
                'UpperLeg.R': (-8 - 2 * sway, 5, 0),
                'LowerLeg.L': (25, 0, 0), 'LowerLeg.R': (16, 0, 0),
                'Hair.L': (2 * follow, -14 + 4 * follow, 2 * sway),
                'Hair.R': (-2 * follow, 14 - 4 * follow, -2 * sway),
                'Hair.Fringe': (9 + 3 * follow, 0, sway),
            }
        for name, rotation in rotations.items():
            rotate_world(name, rotation)
        for b in rig.pose.bones:
            b.keyframe_insert(data_path='rotation_quaternion', frame=f, group=b.name)
    action['description'] = 'In-place looping ascent; arms extended down, hair trails below.' if clip == 'Move' else 'In-place looping fall; arms lifted, knees bent, hair floats upward.'

for img in bpy.data.images:
    if img.source == 'FILE' and img.filepath.lower().endswith('atlas.png'):
        img.filepath = str(SOURCE / 'Atlas.png')
        img.reload()

# A single mesh + original skeleton + three extra hair bones, generic FBX rig.
bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True)
mesh.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(filepath=str(OUT / 'Character_Female_2_Flight.fbx'), use_selection=True,
    object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
    bake_anim_simplify_factor=0, bake_anim_force_startend_keying=True,
    axis_forward='-Z', axis_up='Y', path_mode='AUTO')

mat = mesh.data.materials[0]
mat.use_nodes = True
nodes = mat.node_tree.nodes
tex = nodes.new('ShaderNodeTexImage')
tex.image = bpy.data.images.load(str(SOURCE / 'Atlas.png'))
mat.node_tree.links.new(tex.outputs['Color'], nodes.get('Principled BSDF').inputs['Base Color'])
nodes.get('Principled BSDF').inputs['Roughness'].default_value = .85
tex.interpolation = 'Closest'
bpy.ops.file.pack_all()
scene.render.engine = 'CYCLES'
scene.cycles.samples = 12
scene.render.threads_mode = 'FIXED'
scene.render.threads = 4
scene.render.resolution_x = 480
scene.render.resolution_y = 560
scene.render.resolution_percentage = 100
scene.world.color = (.16, .18, .22)
scene.view_settings.view_transform = 'AgX'
def aim(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat('-Z', 'Y').to_euler()
bpy.ops.object.camera_add(location=(3.5, -7, 3))
cam = bpy.context.object
aim(cam, (0, 0, 1.38))
cam.data.type, cam.data.ortho_scale = 'ORTHO', 4.3
scene.camera = cam
for pos, power, size in [((3, -4, 6), 450, 5), ((-3, -2, 4), 300, 4), ((0, 3, 5), 500, 3)]:
    bpy.ops.object.light_add(type='AREA', location=pos)
    light = bpy.context.object
    light.data.energy, light.data.size = power, size
    aim(light, (0, 0, 1.3))
scene.timeline_markers.clear()
for name in ('Move', 'Fall'):
    marker = scene.timeline_markers.new(name + ' (select Action)', frame=1)
rig.animation_data.action = bpy.data.actions['Move']
scene.frame_set(1)
bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True)
bpy.context.view_layer.objects.active = rig
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == 'VIEW_3D':
            area.spaces.active.region_3d.view_perspective = 'CAMERA'
            area.spaces.active.shading.type = 'MATERIAL'
bpy.ops.wm.save_as_mainfile(filepath=str(HERE / 'Character_Female_2_Flight.blend'))
report = {'source': 'Character_Female_2.fbx', 'fps':30, 'frames':[1,41], 'loop_seconds':40/30,
          'actions':['Move','Fall'], 'hair_weighted_vertices':assigned, 'root_motion':False,
          'scene_modified':False, 'runtime_scripts_modified':False}
(HERE/'AnimationReport.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
for clip in ('Move', 'Fall'):
    rig.animation_data.action = bpy.data.actions[clip]
    for f in range(1, 41, 2):
        scene.frame_set(f)
        scene.render.filepath = str(HERE / 'PreviewFrames' / f'{clip}_{f:02}.png')
        bpy.ops.render.render(write_still=True)
print('ANIMATION_COMPLETE', json.dumps(report))
