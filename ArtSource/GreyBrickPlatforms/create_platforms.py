"""Run with Blender --background --python create_platforms.py from any directory."""
import bpy
import math
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / 'Assets/_Project/_Graphics/GreyBrickPlatforms'
ATLAS = ROOT / 'Assets/_Project/_Graphics/_Asset.Cube World/Cube World - Aug 2023/Atlas.png'
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
bpy.context.scene.unit_settings.system = 'METRIC'
bpy.context.scene.unit_settings.scale_length = 1.0
material = bpy.data.materials.new('Atlas')
material.use_nodes = True
bsdf = material.node_tree.nodes.get('Principled BSDF')
bsdf.inputs['Roughness'].default_value = 0.85
tex = material.node_tree.nodes.new('ShaderNodeTexImage')
tex.image = bpy.data.images.load(str(ATLAS))
material.node_tree.links.new(tex.outputs['Color'], bsdf.inputs['Base Color'])
UV_STONE = (0.013973, 0.799217)
UV_LIGHT = (0.023201, 0.825671)

def stone(name, center, size, uv, bevel):
    bpy.ops.mesh.primitive_cube_add(size=1, location=center)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(material)
    mod = obj.modifiers.new('Soft stone edges', 'BEVEL')
    mod.width = bevel
    mod.segments = 2
    bpy.ops.object.modifier_apply(modifier=mod.name)
    layer = obj.data.uv_layers.active or obj.data.uv_layers.new()
    for loop in layer.data:
        loop.uv = uv
    return obj

for variant, length in [('Short', 1.8), ('Medium', 2.7), ('Long', 3.6)]:
    pieces = []
    # Blender XY = walking plane, Z = up. The origin matches the old ledge centre.
    pieces.append(stone('Recessed mortar', (0, 0, -0.075), (length - .08, 1.02, .4), UV_STONE, .025))
    for row in range(2):
        left = -length / 2 + .02
        right = length / 2 - .02
        x = left
        index = 0
        while x < right - .001:
            width = min(.84 if row == 0 or index > 0 else .42, right - x)
            pieces.append(stone('Masonry', (x + width / 2, 0, -.175 + row * .2),
                                (width - .014, 1.06, .188), UV_LIGHT, .025))
            x += width
            index += 1
    tiles = round(length / .9)
    for i in range(tiles):
        pieces.append(stone('Coping', (-length / 2 + (i + .5) * length / tiles, 0, .2),
                            (length / tiles - .008, 1.1, .15), UV_LIGHT, .025))
    bpy.ops.object.select_all(action='DESELECT')
    for obj in pieces:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = pieces[0]
    bpy.ops.object.join()
    obj = bpy.context.object
    obj.name = f'GreyBrick_Platform_{variant}'
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    bpy.ops.export_scene.fbx(filepath=str(OUTPUT / (obj.name + '.fbx')), use_selection=True,
                             object_types={'MESH'}, axis_forward='-Z', axis_up='Y',
                             apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
                             bake_space_transform=True, bake_anim=False, add_leaf_bones=False)
    obj.hide_set(True)

for obj in bpy.context.scene.objects:
    obj.hide_set(False)
    obj.location.x = {'GreyBrick_Platform_Short': -4, 'GreyBrick_Platform_Medium': 0,
                      'GreyBrick_Platform_Long': 4}[obj.name]
tex.image.pack()
bpy.ops.wm.save_as_mainfile(filepath=str(Path(__file__).parent / 'GreyBrick_Platforms.blend'))
print('PLATFORMS_EXPORTED: Short=1.8, Medium=2.7, Long=3.6; height=.55; depth=1.1')
