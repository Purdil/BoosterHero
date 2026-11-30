"""Blender authoring source. Builds the approval .blend, not Unity assets or FBXs.
Run: blender --background --factory-startup --python create_spring_tower.py
Blender coordinates: XY horizontal, Z up. Future FBX export: -Z forward, Y up.
"""
import bpy
import math
import random
import json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import bmesh

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[2]
OUT.mkdir(parents=True, exist_ok=True)
PREVIEW = OUT / 'Previews'
PREVIEW.mkdir(exist_ok=True)
random.seed(27027)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
for c in list(bpy.data.collections):
    if c.name != 'Collection':
        bpy.data.collections.remove(c)
base = bpy.data.collections.get('Collection')
base.name = 'SPRING_TOWER | Approval model'

def collection(name, parent=base):
    c = bpy.data.collections.new(name)
    parent.children.link(c)
    return c

body_coll = collection('01 | Continuous earth body')
platform_coll = collection('02 | Individual grass platforms')
tree_coll = collection('03 | Individual sakura trees')
flower_coll = collection('04 | Flower clusters')
grass_coll = collection('05 | Grass and stones')
studio = collection('90 | Studio - EXCLUDE FROM FBX', bpy.context.scene.collection)
reference = collection('91 | Character scale reference - EXCLUDE FROM FBX', bpy.context.scene.collection)

def move(obj, coll):
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    coll.objects.link(obj)
    return obj

def mat(name, color):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*color, 1)
    m.use_nodes = True
    b = m.node_tree.nodes.get('Principled BSDF')
    b.inputs['Base Color'].default_value = (*color, 1)
    b.inputs['Roughness'].default_value = .86
    return m

soil = [mat('Soil | '+str(i), c) for i,c in enumerate([
    (.18,.060,.025),(.193,.066,.028),(.205,.072,.032),(.187,.063,.027)])]
soil_top = mat('Soil | Bare modular top', (.255,.104,.050))
ledge_soil = mat('Ledge | Warm clay', (.36,.14,.065))
grass_top = mat('Grass | Spring fresh', (.10,.33,.060))
grass_light = mat('Grass | Young blade', (.22,.46,.075))
grass_dark = mat('Grass | Blade shade', (.06,.22,.035))
bark = mat('Sakura | Bark', (.235,.117,.052))
bark_light = mat('Sakura | Bark light', (.31,.17,.075))
pink = [mat('Sakura | '+n, c) for n,c in [
    ('Blush',(.94,.30,.46)),('Pale', (1,.52,.65)),('Petal light',(1,.72,.77)),
    ('Rose',(.78,.18,.33)),('Cream pink',(1,.58,.69))]]
flower_center = mat('Flower | Warm yellow', (.98,.64,.17))
stone_mat = mat('Stone | Lavender grey', (.32,.34,.43))

def cube(name, pos, size, material, bevel, coll):
    bpy.ops.mesh.primitive_cube_add(size=1, location=pos)
    o = move(bpy.context.object, coll)
    o.name = name
    o.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(material)
    if bevel:
        mod=o.modifiers.new('Soft toy edges', 'BEVEL')
        mod.width=bevel
        mod.segments=2
        bpy.ops.object.modifier_apply(modifier=mod.name)
        mod=o.modifiers.new('Broad planar normals', 'WEIGHTED_NORMAL')
        mod.keep_sharp=True
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return o

def ico(name, pos, size, material, coll, sub=1):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub, radius=1, location=pos)
    o=move(bpy.context.object,coll)
    o.name=name
    o.scale=size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(material)
    return o

def branch(a,b,r1,r2, material,coll):
    a,b=Vector(a),Vector(b)
    d=b-a
    bpy.ops.mesh.primitive_cone_add(vertices=7, radius1=r1, radius2=r2, depth=d.length, location=(a+b)/2)
    o=move(bpy.context.object,coll)
    o.name='Branch'
    o.rotation_euler=d.to_track_quat('Z','Y').to_euler()
    o.data.materials.append(material)
    return o

def joined(objects,name,origin,coll):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:o.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]
    bpy.ops.object.join()
    o=bpy.context.object
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    o.name=name
    bpy.context.scene.cursor.location=origin
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    o['export_unit']=True
    o['future_fbx']=name+'.fbx'
    return o

# Body has full 8x8 footprint at both ends: no cap, overhang or termination.
perimeter=[]
for corner in range(4):
    cx=3.76 if corner in (0,3) else -3.76
    cy=3.76 if corner<2 else -3.76
    for step in range(5):
        angle=math.radians(corner*90+step*22.5)
        perimeter.append((cx+math.cos(angle)*.24,cy+math.sin(angle)*.24))
n=len(perimeter)
heights=[0,3.9,7.7,11.6,15.4,19.3,23.1,26.9,30]
verts=[]
for i,z in enumerate(heights):
    for j,(x,y) in enumerate(perimeter):
        dz=0 if i in (0,len(heights)-1) else .09*math.sin(j*.45+i*1.2)
        verts.append((x,y,z+dz))
faces=[]
indices=[]
for r in range(len(heights)-1):
    for j in range(n):
        faces.append((r*n+j,r*n+(j+1)%n,(r+1)*n+(j+1)%n,(r+1)*n+j))
        indices.append([0,1,2,1,0,1,2,1][r])
faces.append(tuple(reversed(range(n))))
indices.append(0)
faces.append(tuple((len(heights)-1)*n+j for j in range(n)))
indices.append(4)
mesh=bpy.data.meshes.new('EarthBody | Connected manifold 8x8x30')
mesh.from_pydata(verts,[],faces)
mesh.update()
earth=bpy.data.objects.new('EarthBody_8x8x30',mesh)
body_coll.objects.link(earth)
for m in soil+[soil_top]:mesh.materials.append(m)
for p,mi in zip(mesh.polygons,indices):
    p.material_index=mi
    p.use_smooth=len(p.vertices)==4
earth['export_unit']=True
earth['future_fbx']='EarthBody_8x8x30.fbx'
earth['top_rule']='Bare dirt, flat Z=30. Same footprint as Z=0 for continuation.'

# Reusable platform prototype. Origin is walking surface center; grass is soft,
# slightly uneven at its lower edge rather than a sharp architectural slab.
parts=[cube('Ledge earth',(0,0,-.28),(2.9,1.50,.49),ledge_soil,.16,platform_coll),
       cube('Soft sod',(0,0,-.055),(3.02,1.62,.23),grass_top,.12,platform_coll)]
for x in [-1.18,-.74,-.26,.27,.76,1.18]:
    parts.append(ico('Sod fringe',(x,-.69,-.16),(.25,.12,.12),grass_top,platform_coll,1))
platform=joined(parts,'Platform_F0_01',(0,0,0),platform_coll)
platforms=[]
def rot(v,angle):
    x,y,z=v
    a=math.radians(angle)
    return Vector((x*math.cos(a)-y*math.sin(a),x*math.sin(a)+y*math.cos(a),z))

for face in range(4):
    for row in range(6):
        p=platform if face==0 and row==0 else platform.copy()
        if p!=platform:platform_coll.objects.link(p)
        p.name=f'Platform_F{face}_{row+1:02}'
        p['future_fbx']=p.name+'.fbx'
        p.location=rot((-1.65 if row%2==0 else 1.65,-4.43,3+row*4.4),face*90)
        p.rotation_euler.z=math.radians(face*90)
        platforms.append(p)

# Each tree is one independently exportable mesh. Forked branches carry
# irregular faceted clusters, preserving the rounded-block reference style.
def sakura(name,root,angle,scale=1):
    pieces=[]
    branches=[((0,0,0),(.68,0,.5),.23,.19),
              ((.68,0,.5),(1.35,.03,1.32),.19,.13),
              ((1.35,.03,1.32),(1.58,0,2.15),.13,.065),
              ((.80,0,.66),(.59,-.56,1.56),.13,.055),
              ((1.21,.02,1.12),(1.95,.52,1.76),.12,.05),
              ((1.55,0,1.87),(2.10,-.30,2.44),.08,.035)]
    for a,b,r1,r2 in branches:pieces.append(branch(a,b,r1,r2,bark,tree_coll))
    clusters=[(.64,-.57,1.87),(1.1,-.34,2.36),(1.61,.10,2.62),
              (1.98,.55,2.15),(2.25,-.22,2.67),(1.63,-.57,2.18)]
    for i,center in enumerate(clusters):
        # Main beveled low-poly blossom mass with smaller petal tufts.
        c=Vector(center)
        pieces.append(ico('Sakura crown',c,(.67,.62,.61),pink[i%len(pink)],tree_coll,2))
        for j in range(4):
            d=Vector((random.uniform(-.52,.52),random.uniform(-.50,.50),random.uniform(-.30,.52)))
            o=cube('Blossom tuft',c+d,(.38,.35,.30),pink[(i+j+1)%len(pink)],.075,tree_coll)
            o.rotation_euler=(random.uniform(-.4,.4),random.uniform(-.4,.4),random.uniform(0,math.pi))
            pieces.append(o)
    o=joined(pieces,name,(0,0,0),tree_coll)
    o.location=root
    o.rotation_euler.z=math.radians(angle)
    o.scale=(scale,)*3
    o['attachment']='Root at local origin, diagonal outward trunk. Decorative, no collider.'
    return o

trees=[]
trees.append(sakura('Sakura_Wall_Front_Lower',(-3.66,-3.90,8.1),-130,1.05))
trees.append(sakura('Sakura_Wall_Front_Upper',(-3.66,-3.90,23),-130,1.05))
trees.append(sakura('Sakura_Wall_Right_Middle',(3.91,.70,15.3),8,1.05))
trees.append(sakura('Sakura_Wall_Back_Lower',(3.6,3.9,8.1),50,1.05))
trees.append(sakura('Sakura_Wall_Back_Upper',(3.6,3.9,23),50,1.05))
trees.append(sakura('Sakura_Wall_Left_Middle',(-3.91,-.70,15.3),188,1.05))
# Small flowering saplings placed toward the edge of ledges.
for face,row in [(0,3),(1,1),(2,3),(3,1)]:
    platform_obj=platforms[face*6+row]
    root=platform_obj.location+rot((.92,.19,.02),face*90)
    trees.append(sakura(f'Sakura_Ledge_F{face}',root,face*90-20,.36))

def flower(pos, radius=.12):
    pos=Vector(pos)
    pieces=[]
    height=random.uniform(.14,.28)
    pieces.append(branch(pos,pos+Vector((0,0,height)),.018,.014,grass_dark,flower_coll))
    center=pos+Vector((0,0,height))
    for i in range(5):
        a=math.tau*i/5
        p=center+Vector((math.cos(a)*radius*.64,math.sin(a)*radius*.64,0))
        o=ico('Five-petal spring flower',p,(radius*.7,radius*.45,.045),pink[1+i%2],flower_coll,1)
        o.rotation_euler.z=a
        pieces.append(o)
    pieces.append(ico('Flower center',center+Vector((0,0,.02)),(.045,.045,.035),flower_center,flower_coll,1))
    return pieces

for i,p in enumerate(platforms):
    face=i//6
    pieces=[]
    # Keep center/front portion of each ledge free for landing.
    for j in range(5):
        local=(random.uniform(-1.1,1.1),random.uniform(.20,.52),.07)
        pieces.extend(flower(local,.115 if j%2 else .14))
    cluster=joined(pieces,f'Flowers_F{face}_{i%6+1:02}',(0,0,0),flower_coll)
    cluster.location=p.location
    cluster.rotation_euler.z=p.rotation_euler.z
    leaves=[]
    for j in range(6):
        x=random.choice([-1.15,1.15])+random.uniform(-.10,.10)
        y=random.uniform(-.4,.35)
        a=Vector((x,y,.04))
        b=a+Vector((random.uniform(-.12,.12),random.uniform(-.10,.10),random.uniform(.15,.35)))
        leaves.append(branch(a,b,.045,0,grass_light if j%2 else grass_dark,grass_coll))
    if i%3==1:
        for j in range(3):
            leaves.append(ico('Small stone',(-1.03+j*.18,.04,.13),(.16,.12,.16-j*.025),stone_mat,grass_coll,1))
    patch=joined(leaves,f'GrassStones_F{face}_{i%6+1:02}',(0,0,0),grass_coll)
    patch.location=p.location
    patch.rotation_euler.z=p.rotation_euler.z

# Scale reference is explicitly excluded from all future model export groups.
char_path=ROOT/'Assets/_Project/_Graphics/_Asset.Cube World/Cube World - Aug 2023/Characters/OBJ/Character_Female_2.obj'
if char_path.exists():
    before=set(bpy.data.objects)
    bpy.ops.wm.obj_import(filepath=str(char_path))
    imported=[o for o in bpy.data.objects if o not in before]
    for o in imported:
        move(o,reference)
        if o.type=='MESH':
            o.name='Character | scale reference only'
            for m in o.data.materials:
                if not m:continue
                m.use_nodes=True
                bsdf=m.node_tree.nodes.get('Principled BSDF')
                bsdf.inputs['Roughness'].default_value=.85
                tex=next((n for n in m.node_tree.nodes if n.type=='TEX_IMAGE'),None)
                if not tex:tex=m.node_tree.nodes.new('ShaderNodeTexImage')
                atlas_path=ROOT/'Assets/_Project/_Graphics/_Asset.Cube World/Cube World - Aug 2023/Atlas.png'
                tex.image=bpy.data.images.load(str(atlas_path),check_existing=True)
                m.node_tree.links.new(tex.outputs['Color'],bsdf.inputs['Base Color'])
            bpy.context.view_layer.update()
            world_corners=[o.matrix_world@Vector(v) for v in o.bound_box]
            height=max(v.z for v in world_corners)-min(v.z for v in world_corners)
            o.scale*=1.5/height
            o.rotation_euler.z=math.radians(-8)
            bpy.context.view_layer.update()
            minz=min((o.matrix_world@Vector(v)).z for v in o.bound_box)
            o.location=Vector((-1.9,-4.85,3.065-minz))

# Every element stays separate but one root lets the entire tower move as one.
root=bpy.data.objects.new('SpringTower_ASSEMBLY | Select to move all',None)
base.objects.link(root)
root.empty_display_type='PLAIN_AXES'
root.empty_display_size=1
for coll in [body_coll,platform_coll,tree_coll,flower_coll,grass_coll]:
    for o in coll.objects:o.parent=root
root['approval_stage']='Whole Blender assembly only. FBX export and Unity wiring await approval.'
root['style']='Rounded low-poly, warm earth, spring sakura, bare modular top.'

scene=bpy.context.scene
scene.unit_settings.system='METRIC'
scene.unit_settings.scale_length=1
scene.render.engine='CYCLES'
scene.cycles.samples=24
scene.cycles.use_denoising=True
scene.render.image_settings.file_format='PNG'
scene.render.resolution_percentage=100
scene.render.film_transparent=False
scene.world.color=(.24,.30,.25)
world=scene.world
world.use_nodes=True
world.node_tree.nodes['Background'].inputs['Color'].default_value=(.63,.79,.70,1)
world.node_tree.nodes['Background'].inputs['Strength'].default_value=.45
scene.view_settings.view_transform='AgX'

def light(name,pos,energy,size,color):
    data=bpy.data.lights.new(name,'AREA')
    data.energy=energy
    data.shape='DISK'
    data.size=size
    data.color=color
    o=bpy.data.objects.new(name,data)
    studio.objects.link(o)
    o.location=pos
    o.rotation_euler=(Vector((0,0,15))-o.location).to_track_quat('-Z','Y').to_euler()

light('Key | Warm softbox',(-15,-23,40),14000,18,(1,.88,.80))
light('Fill | Cool softbox',(20,-5,24),4500,16,(.80,.91,1))
light('Rim | Blossom glow',(-4,15,34),8000,14,(1,.85,.87))
floor=cube('Studio ground - exclude',(0,0,-.22),(2000,2000,.3),mat('Studio | Mint',(.58,.77,.65)),0,studio)

def camera(name,pos,target,ortho):
    data=bpy.data.cameras.new(name)
    data.type='ORTHO'
    data.ortho_scale=ortho
    data.lens=50
    o=bpy.data.objects.new(name,data)
    studio.objects.link(o)
    o.location=pos
    o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
    return o

main=camera('Camera | Approval front',(44,-65,43),(0,0,15.0),38.2)
detail=camera('Camera | Sakura and platform detail',(18,-30,22),(-1,-2,13),15)
back=camera('Camera | Approval reverse',(-44,65,43),(0,0,15),38.2)
scene.camera=main
scene.render.resolution_x=1200
scene.render.resolution_y=1600

# Persist source reference inside the .blend as well as the production script.
ref_path=Path('C:/Users/ydowo/.codex/generated_images/01a17ce8-7092-7132-b67b-a51c60a9f639/exec-285773e3-acf3-45cb-bffd-a292f714528b.png')
if ref_path.exists():bpy.data.images.load(str(ref_path),check_existing=True).pack()
for image in list(bpy.data.images):
    if image.source=='FILE' and image.users==0 and not image.packed_file:
        if not Path(bpy.path.abspath(image.filepath)).exists():
            bpy.data.images.remove(image)
bpy.ops.file.pack_all()
readme=bpy.data.texts.new('README | Approval and export groups')
readme.write('SPRING TOWER - BLENDER APPROVAL ASSEMBLY\n\nOne full .blend assembly. Not destructively merged.\n01-05 collections contain independently named export meshes.\nEach export mesh has export_unit=True and future_fbx custom properties.\nBody: one closed connected mesh, 8x8x30, bare flat top at Z=30.\nPlatform origins: grass surface center. Tree origins: wall/ground attachment.\nStudio and scale reference collections must be excluded from FBX.\nNo FBX export or Unity scene changes have been made at this stage.\nFuture FBX axes: -Z forward / Y up; meters, scale 1.\n')

# Structural validation of the actual Blender mesh, stored as a report only.
bm=bmesh.new()
bm.from_mesh(earth.data)
bm.verts.ensure_lookup_table()
seen={bm.verts[0]}
queue=[bm.verts[0]]
while queue:
    v=queue.pop()
    for edge in v.link_edges:
        other=edge.other_vert(v)
        if other not in seen:seen.add(other);queue.append(other)
report={'blender':bpy.app.version_string,'body_vertices':len(bm.verts),
        'body_connected_vertices':len(seen),'body_non_manifold_edges':sum(not e.is_manifold for e in bm.edges),
        'body_dimensions':list(earth.dimensions),'top_bare':True,'platforms':len(platforms),'sakura_trees':len(trees),
        'fbx_exported':False,'unity_modified':False,
        'export_elements':[{ 'name':o.name,'category':coll.name,'vertices':len(o.data.vertices),
                            'origin':list(o.location),'future_fbx':o.get('future_fbx')}
                           for coll in [body_coll,platform_coll,tree_coll,flower_coll,grass_coll]
                           for o in coll.objects if o.type=='MESH']}
bm.free()
(OUT/'ModelReport.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
assert report['body_non_manifold_edges']==0
assert report['body_vertices']==report['body_connected_vertices']
assert all(len(o.data.materials)>0 for c in [body_coll,platform_coll,tree_coll,flower_coll,grass_coll] for o in c.objects)

# Store a useful opening viewport, showing material colors and the whole model.
bpy.ops.object.select_all(action='DESELECT')
root.select_set(True)
bpy.context.view_layer.objects.active=root
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            space=area.spaces.active
            space.shading.type='MATERIAL'
            space.region_3d.view_perspective='CAMERA'
            space.overlay.show_extras=False
scene.render.filepath=str(PREVIEW/'Spring_Approval.png')
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Spring_EarthTower_Approval.blend'))
bpy.ops.render.render(write_still=True)
scene.camera=detail
scene.render.resolution_x=1400
scene.render.resolution_y=1100
scene.render.filepath=str(PREVIEW/'Spring_Detail.png')
bpy.ops.render.render(write_still=True)
scene.camera=back
scene.render.resolution_x=1200
scene.render.resolution_y=1600
scene.render.filepath=str(PREVIEW/'Spring_Reverse.png')
bpy.ops.render.render(write_still=True)
print('SPRING_TOWER_COMPLETE',json.dumps({k:v for k,v in report.items() if k!='export_elements'}))
