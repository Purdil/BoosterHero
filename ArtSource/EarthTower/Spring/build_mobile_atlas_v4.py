"""Angular low-poly spring kit, one shared albedo/normal atlas and material.
Blender-only approval source. Preserves assembly placements and export roots.
"""
import bpy
import math
import json
import numpy as np
from pathlib import Path
from mathutils import Vector

OUT=Path(__file__).resolve().parent
PREVIEW=OUT/'Previews'
bpy.ops.wm.open_mainfile(filepath=str(OUT/'Spring_EarthTower_Mobile_v3.blend'))
scene=bpy.context.scene
bpy.context.view_layer.update()
exports=[o for o in scene.objects if o.type=='MESH' and o.get('export_unit')]
transforms={o.name:o.matrix_world.copy() for o in exports}
body_before=tuple(tuple(v.co) for v in bpy.data.objects['EarthBody_8x8x30'].data.vertices)
trees=sorted([o for o in exports if o.name.startswith('Sakura_')],key=lambda o:o.name)
platforms=sorted([o for o in exports if o.name.startswith('Platform_')],key=lambda o:o.name)
old_platform=platforms[0].data.copy()
with bpy.data.libraries.load(str(OUT/'Spring_EarthTower_SakuraDetail_v2.blend'),link=False) as (source,data):
    data.meshes=[n for n in source.meshes if n.startswith('Sakura_Wall_Right_Middle | Layered')]
high_tree=data.meshes[0]
assert high_tree is not None

bake=bpy.data.scenes.new('Temporary kit atlas bake')
bake.render.engine='CYCLES';bake.cycles.samples=16
bpy.context.window.scene=bake
placeholder=bpy.data.materials.new('Bake placeholder');placeholder.diffuse_color=(.8,.4,.5,1)

def cube(pos,size,bevel,rotation=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=pos)
    o=bpy.context.object;o.dimensions=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    mod=o.modifiers.new('Single-step soft block corners','BEVEL');mod.width=bevel;mod.segments=1
    bpy.ops.object.modifier_apply(modifier=mod.name)
    o.rotation_euler.z=rotation
    o.data.materials.append(placeholder)
    return o

def branch(a,b,r1,r2):
    a,b=Vector(a),Vector(b);d=b-a
    bpy.ops.mesh.primitive_cone_add(vertices=5,radius1=r1,radius2=r2,depth=d.length,location=(a+b)/2)
    o=bpy.context.object;o.rotation_euler=d.to_track_quat('Z','Y').to_euler();o.data.materials.append(placeholder)
    group=o.vertex_groups.new(name='BakeBarkVertices');group.add(list(range(len(o.data.vertices))),1.0,'REPLACE')
    return o

def merge(parts,name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]
    bpy.ops.object.join();o=bpy.context.object
    bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    bake.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    o.name=name
    return o

forks=[((0,0,0),(.68,0,.5),.23,.185),((.68,0,.5),(1.30,.03,1.26),.185,.125),
       ((1.30,.03,1.26),(1.57,0,2.05),.125,.06),((.82,0,.68),(.57,-.55,1.52),.12,.045),
       ((1.2,.02,1.12),(1.95,.52,1.78),.105,.038),((1.50,0,1.82),(2.10,-.30,2.39),.075,.028)]
parts=[branch(a,b,r1,r2) for a,b,r1,r2 in forks]
# Flattened, rotated, uneven box clusters replace the spherical silhouette.
lobes=[((.61,-.57,1.91),(1.04,.83,.79),-.20),((1.05,-.37,2.40),(1.07,.88,.77),.18),
       ((1.59,.10,2.64),(1.10,.84,.79),-.15),((2,.55,2.17),(.98,.90,.76),.27),
       ((2.29,-.25,2.66),(1.05,.86,.76),-.24),((1.63,-.61,2.16),(1.06,.85,.77),.13),
       ((2.10,.10,2.92),(.89,.77,.64),.32)]
parts.extend(cube(c,s,.10,a) for c,s,a in lobes)
low_tree=merge(parts,'Bake angular sakura')
low_platform=merge([cube((0,0,-.28),(2.9,1.50,.49),.13),cube((0,0,-.055),(3.02,1.62,.23),.09)],'Bake low platform')

def unwrap(o,vmin,vmax):
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(65),island_margin=.035)
    bpy.ops.object.mode_set(mode='OBJECT')
    for loop in o.data.uv_layers.active.data:
        loop.uv.x=.025+.95*loop.uv.x
        loop.uv.y=vmin+(vmax-vmin)*loop.uv.y
    # Fix triangle diagonals before tangent-space baking and future FBX export.
    mod=o.modifiers.new('Stable bake triangulation','TRIANGULATE')
    bpy.ops.object.modifier_apply(modifier=mod.name)
    o.data.materials.clear();o.data.materials.append(placeholder)

unwrap(low_tree,.37,.98)
unwrap(low_platform,.19,.33)
bark_group=low_tree.vertex_groups['BakeBarkVertices'].index
bark_vertices={v.index for v in low_tree.data.vertices if any(g.group==bark_group and g.weight>.5 for g in v.groups)}
bark_faces={p.index for p in low_tree.data.polygons if all(v in bark_vertices for v in p.vertices)}
assert len(bark_faces)==96
albedo=bpy.data.images.new('SpringKit_Albedo_1024',width=1024,height=1024,alpha=False)
normal=bpy.data.images.new('SpringKit_Normal_1024',width=1024,height=1024,alpha=False)
normal.colorspace_settings.name='Non-Color'
albedo.generated_color=(.8,.4,.5,1);normal.generated_color=(.5,.5,1,1)
material=bpy.data.materials.new('SpringKit | Shared opaque Albedo + Normal')
material.use_nodes=True
nodes=material.node_tree.nodes
shader=nodes.get('Principled BSDF');shader.inputs['Roughness'].default_value=.85
color_node=nodes.new('ShaderNodeTexImage');color_node.name='Shared Albedo Atlas';color_node.image=albedo
normal_node=nodes.new('ShaderNodeTexImage');normal_node.name='Shared Tangent Normal Atlas';normal_node.image=normal
for o in [low_tree,low_platform]:o.data.materials[0]=material
settings=bake.render.bake
settings.use_selected_to_active=True;settings.cage_extrusion=.46;settings.max_ray_distance=1.3
settings.margin=8;settings.use_clear=False
settings.use_pass_direct=False;settings.use_pass_indirect=False;settings.use_pass_color=True
settings.normal_space='TANGENT'

def bake_pair(highmesh,low):
    high=bpy.data.objects.new('Bake detailed source',highmesh);bake.collection.objects.link(high)
    bpy.ops.object.select_all(action='DESELECT');high.select_set(True);low.select_set(True)
    bpy.context.view_layer.objects.active=low
    nodes.active=color_node;bpy.ops.object.bake(type='DIFFUSE')
    nodes.active=normal_node;bpy.ops.object.bake(type='NORMAL')
    bpy.data.objects.remove(high,do_unlink=True)

bake_pair(high_tree,low_tree)
bake_pair(old_platform,low_platform)

# Reserve the bottom atlas strip for ALL other kit colors with flat normals.
# A non-degenerate UV polygon inside each padded tile supplies valid tangents.
pixels=np.array(albedo.pixels[:],dtype=np.float32).reshape(1024,1024,4)
npixels=np.array(normal.pixels[:],dtype=np.float32).reshape(1024,1024,4)
npixels[:164,:,:]=(.5,.5,1,1)
swatches={}
def swatch(mat):
    key=mat.name
    if key not in swatches:
        index=len(swatches);assert index<32
        x=index%8;y=index//8
        bsdf=mat.node_tree.nodes.get('Principled BSDF') if mat.use_nodes else None
        color=bsdf.inputs['Base Color'].default_value[:] if bsdf else mat.diffuse_color[:]
        # Image buffer values used by this sRGB atlas need sRGB encoding;
        # Principled material constants above are scene-linear.
        encoded=[12.92*c if c<=.0031308 else 1.055*(c**(1/2.4))-.055 for c in color[:3]]+[1]
        pixels[y*40:(y+1)*40,x*128:(x+1)*128,:]=encoded
        swatches[key]=((x*128+64)/1024,(y*40+20)/1024)
    return swatches[key]

bpy.context.window.scene=scene
for o in trees:
    o.data=low_tree.data;o['detail_revision']='mobile v4 | angular shared mesh, baked tangent normal + albedo'
for o in platforms:o.data=low_platform.data
seen=set()
for o in exports:
    if o.data.as_pointer() in seen:continue
    seen.add(o.data.as_pointer())
    if o.name.startswith(('Sakura_','Platform_')):continue
    mesh=o.data
    uv=mesh.uv_layers.active or mesh.uv_layers.new(name='SharedKitAtlasUV')
    for p in mesh.polygons:
        oldmat=mesh.materials[p.material_index]
        u,v=swatch(oldmat)
        for j,li in enumerate(p.loop_indices):
            a=math.tau*j/len(p.loop_indices)
            uv.data[li].uv=(u+.012*math.cos(a),v+.009*math.sin(a))
        p.material_index=0
    mesh.materials.clear();mesh.materials.append(material)

# Keep the low-poly trunk a clean shared bark color; avoid projection holes
# around intersecting forks. Identify the 96 branch triangles by vertex group,
# because Blender join/triangulate does not promise a polygon ordering.
bark_material=bpy.data.materials.get('Sakura v2 | Bark warm') or bpy.data.materials['Sakura | Bark']
u,v=swatch(bark_material)
uv=trees[0].data.uv_layers.active
for p in trees[0].data.polygons:
    if p.index not in bark_faces:continue
    for j,li in enumerate(p.loop_indices):
        angle=math.tau*j/len(p.loop_indices)
        uv.data[li].uv=(u+.012*math.cos(angle),v+.009*math.sin(angle))

pixels[:,:,3]=1;npixels[:,:,3]=1
albedo.pixels.foreach_set(pixels.reshape(-1));albedo.update()
normal.pixels.foreach_set(npixels.reshape(-1));normal.update()
for image,name in [(albedo,'SpringKit_Albedo_1024.png'),(normal,'SpringKit_Normal_1024.png')]:
    image.filepath_raw=str(OUT/name);image.file_format='PNG';image.save();image.pack()
material.node_tree.links.new(color_node.outputs['Color'],shader.inputs['Base Color'])
normal_map=nodes.new('ShaderNodeNormalMap');normal_map.space='TANGENT';normal_map.inputs['Strength'].default_value=.85
material.node_tree.links.new(normal_node.outputs['Color'],normal_map.inputs['Color'])
material.node_tree.links.new(normal_map.outputs['Normal'],shader.inputs['Normal'])

bpy.data.objects.remove(low_tree,do_unlink=True);bpy.data.objects.remove(low_platform,do_unlink=True)
bpy.data.scenes.remove(bake)
if high_tree.users==0:bpy.data.meshes.remove(high_tree)
if old_platform.users==0:bpy.data.meshes.remove(old_platform)
bpy.context.view_layer.update()
for name,matrix in transforms.items():
    assert all(abs(a-b)<1e-6 for ra,rb in zip(matrix,bpy.data.objects[name].matrix_world) for a,b in zip(ra,rb))
assert body_before==tuple(tuple(v.co) for v in bpy.data.objects['EarthBody_8x8x30'].data.vertices)
assert all(len(o.data.materials)==1 and o.data.materials[0]==material for o in exports)
assert all(o.data.uv_layers.active is not None for o in exports)
def tris(mesh):mesh.calc_loop_triangles();return len(mesh.loop_triangles)
report={'total_triangles':sum(tris(o.data) for o in exports),'tree_triangles':tris(trees[0].data),
        'platform_triangles':tris(platforms[0].data),'export_elements':len(exports),'shared_kit_materials':1,
        'all_elements_use_same_material':True,'atlas_resolution':[1024,1024],
        'albedo_atlases':1,'normal_atlases':1,'normal_convention':'Tangent-space OpenGL (+Y), Non-Color',
        'tree_shared_meshes':len({o.data.as_pointer() for o in trees}),'platform_shared_meshes':len({o.data.as_pointer() for o in platforms}),
        'opaque':True,'transforms_preserved':True,'body_geometry_preserved':True,'device_profiled':False,
        'character_and_studio_excluded':True,'fbx_exported':False,'unity_modified':False}
(OUT/'Mobile_Atlas_v4_Report.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
note=bpy.data.texts.new('Mobile v4 | Shared kit atlas')
note.write(json.dumps(report,indent=2)+'\nAll gameplay environment elements share one material and one UV layout across albedo and normal maps.\nCharacter and studio are reference-only and excluded.\n')
scene.camera=bpy.data.objects['Camera | Approval front']
scene.render.resolution_x=1200;scene.render.resolution_y=1600;scene.cycles.samples=24
scene.render.filepath=str(PREVIEW/'Spring_Mobile_Atlas_v4.png')
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Spring_EarthTower_Mobile_Atlas_v4.blend'))
bpy.ops.render.render(write_still=True)
scene.camera=bpy.data.objects['Camera | Sakura flower closeup v2']
scene.render.resolution_x=1400;scene.render.resolution_y=1200
scene.render.filepath=str(PREVIEW/'Spring_Mobile_Atlas_Closeup_v4.png')
bpy.ops.render.render(write_still=True)
print('MOBILE_ATLAS_V4_COMPLETE',json.dumps(report))
