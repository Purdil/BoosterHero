"""Blender-only approval model matching the approved character-style concept.
No FBX export and no Unity changes. Prior approved Spring sources are preserved.
"""
import bpy, math, json
import numpy as np
from pathlib import Path
from mathutils import Vector
OUT=Path(__file__).resolve().parent;OUT.mkdir(parents=True,exist_ok=True)
PREVIEW=OUT/'Previews';PREVIEW.mkdir(exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(OUT.parent/'Spring_EarthTower_Mobile_Atlas_v4.blend'))
scene=bpy.context.scene;bpy.context.view_layer.update()
exports=[o for o in scene.objects if o.type=='MESH' and o.get('export_unit')]
body=bpy.data.objects['EarthBody_8x8x30'];body_vertices=[tuple(v.co) for v in body.data.vertices]
palette=[('soil', (0.78, 0.64, 0.58)), ('bark', (0.53, 0.36, 0.29)), ('grass', (0.52, 0.79, 0.32)), ('grass_light', (0.72, 0.88, 0.46)), ('pink', (1, 0.57, 0.72)), ('pink_light', (1, 0.82, 0.88)), ('pink_dark', (0.94, 0.39, 0.59)), ('petal', (1, 0.95, 0.95)), ('cream', (1, 0.94, 0.7)), ('shrub', (0.39, 0.68, 0.29)), ('stone', (0.78, 0.82, 0.62)), ('accent', (0.87, 0.73, 0.67)), ('cloud', (1, 0.97, 0.97)), ('backdrop', (0.88, 0.62, 0.72)), ('backdrop_light', (0.98, 0.79, 0.85)), ('sakura_ground', (.96, .78, .78))]
color=np.ones((1024,1024,4),np.float32);normal=np.ones_like(color);normal[:,:,:3]=(.5,.5,1)
swatches={}
for i,(name,rgb) in enumerate(palette):
    x=(i%4)*256;y=(i//4)*256;color[y:y+256,x:x+256,:3]=rgb;swatches[name]=((x+128)/1024,(y+128)/1024)
material=bpy.data.materials.new('SpringBlockKit | Shared opaque Albedo + Normal');material.use_nodes=True
shader=material.node_tree.nodes.get('Principled BSDF');shader.inputs['Roughness'].default_value=.83
images=[]
for name,array in [('SpringBlockKit_Albedo_1024',color),('SpringBlockKit_Normal_1024',normal)]:
    image=bpy.data.images.new(name,1024,1024,alpha=False)
    if 'Normal' in name:image.colorspace_settings.name='Non-Color'
    image.pixels.foreach_set(array.reshape(-1));image.update();image.filepath_raw=str(OUT/(name+'.png'));image.file_format='PNG';image.save();image.pack();images.append(image)
c=material.node_tree.nodes.new('ShaderNodeTexImage');c.name='Shared Albedo Atlas';c.image=images[0]
n=material.node_tree.nodes.new('ShaderNodeTexImage');n.name='Shared Tangent Normal Atlas';n.image=images[1]
nm=material.node_tree.nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.65
material.node_tree.links.new(c.outputs['Color'],shader.inputs['Base Color']);material.node_tree.links.new(n.outputs['Color'],nm.inputs['Color']);material.node_tree.links.new(nm.outputs['Normal'],shader.inputs['Normal'])
def atlas(mesh,key):
    mesh.materials.clear();mesh.materials.append(material);uv=mesh.uv_layers.active or mesh.uv_layers.new(name='SpringBlockAtlasUV');uv.name='SpringBlockAtlasUV';u,v=swatches[key]
    for p in mesh.polygons:
        p.material_index=0
        for j,li in enumerate(p.loop_indices):
            a=j*math.tau/len(p.loop_indices);uv.data[li].uv=(u+.07*math.cos(a),v+.07*math.sin(a))
def box(position,size,key,bevel=.04,segments=1):
    bpy.ops.mesh.primitive_cube_add(size=1,location=position);o=bpy.context.object;o.dimensions=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        mod=o.modifiers.new('Character style small bevel','BEVEL');mod.width=bevel;mod.segments=segments
        bpy.ops.object.modifier_apply(modifier=mod.name)
        for p in o.data.polygons:p.use_smooth=True
        mod=o.modifiers.new('Broad flat face normals','WEIGHTED_NORMAL');mod.keep_sharp=True;mod.weight=50
        bpy.ops.object.modifier_apply(modifier=mod.name)
    atlas(o.data,key);return o
def merge(parts,name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object
    bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');o.name=name
    # Stable triangulation keeps face normals and the future FBX tangent basis.
    mod=o.modifiers.new('Stable triangles','TRIANGULATE');bpy.ops.object.modifier_apply(modifier=mod.name)
    return o
def branch(a,b,width):
    a,b=Vector(a),Vector(b);o=box((a+b)/2,(width,width,(b-a).length+.08),'bark',.035,1)
    o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler();return o
def flower(center,normal,size,petal='petal'):
    c=Vector(center);n=Vector(normal).normalized();u=Vector((1,0,0))
    if abs(n.dot(u))>.9:u=Vector((0,1,0))
    u=(u-n*u.dot(n)).normalized();v=n.cross(u)
    orientation=n.to_track_quat('Y','Z').to_euler();parts=[]
    for direction in [u,-u,v,-v]:
        o=box(c+direction*size*.62,(size*.84,size*.22,size*.84),petal,0);o.rotation_euler=orientation;parts.append(o)
    o=box(c+n*size*.16,(size*.46,size*.32,size*.46),'cream',0);o.rotation_euler=orientation;parts.append(o);return parts
crowns={
 'A':[((1.20,0,1.96),(1.26,1.20,1.17)),((.85,-.32,1.82),(.92,.94,.86)),((1.60,-.16,1.98),(.90,.99,.95)),((1.15,.24,2.46),(.98,.90,.73)),((.83,.29,2.20),(.85,.88,.85))],
 'B':[((1.20,0,1.90),(1.20,1.15,1.05)),((1.14,-.40,1.94),(1.05,.90,.92)),((.78,.15,2.09),(.92,.92,.95)),((1.64,.22,2.20),(.90,.90,.92)),((1.20,.14,2.52),(.98,.90,.68))],
 'C':[((1.21,0,2.02),(1.28,1.26,1.22)),((.98,-.36,1.77),(.98,.95,.82)),((1.59,-.17,1.91),(.92,1.02,.90)),((.84,.25,2.18),(.95,.94,.90)),((1.27,.09,2.50),(.95,1.00,.65))]
}
blossoms={
 'A':[((.95,-.83,1.87),(0,-1,0),.22),((2.09,-.16,1.98),(1,0,0),.21),((1.15,.73,2.40),(0,1,0),.23)],
 'B':[((1.15,-.89,1.99),(0,-1,0),.22),((2.13,.22,2.20),(1,0,0),.21),((1.64,.71,2.20),(0,1,0),.23)],
 'C':[((.98,-.875,1.83),(0,-1,0),.22),((2.09,-.17,1.91),(1,0,0),.21),((.84,.76,2.18),(0,1,0),.23)]
}
tree_meshes={};tree_protos=[]
for variant,blocks in crowns.items():
    parts=[branch((0,0,.02),(.60,0,.36),.34),branch((.60,0,.36),(.94,0,1.08),.31),branch((.92,0,1.02),(1.18,0,1.52),.27)]
    keys=['pink_light','pink','pink_dark','pink_light','pink']
    for (center,size),key in zip(blocks,keys):parts.append(box(center,size,key,.095,2))
    for center,normal,size in blossoms[variant]:parts+=flower(center,normal,size)
    proto=merge(parts,'SpringBlock_SakuraTree_'+variant);tree_protos.append(proto);tree_meshes[variant]=proto.data
tree_mesh=tree_meshes['A']
# Sakura avenue ledges: warm blush soil, fresh turf and low petal carpets.
def fallen_petal(p,size=.18,key='pink_light',angle=0):
    o=box(p,(size,size*.65,.035),key,0);o.rotation_euler.z=angle;return o

def sakura_flower(center,normal,size,key='petal'):
    c=Vector(center);n=Vector(normal).normalized();u=Vector((1,0,0))
    if abs(n.dot(u))>.9:u=Vector((0,1,0))
    u=(u-n*u.dot(n)).normalized();v=n.cross(u);orientation=n.to_track_quat('Y','Z').to_euler();parts=[]
    for j in range(5):
        angle=j*math.tau/5+.18;direction=u*math.cos(angle)+v*math.sin(angle)
        o=box(c+direction*size*.64+n*(j*size*.02),(size*.79,size*.22,size*.79),key,0);o.rotation_euler=orientation;parts.append(o)
    o=box(c+n*size*.18,(size*.40,size*.30,size*.40),'cream',0);o.rotation_euler=orientation;parts.append(o);return parts

plate_meshes={};plate_protos=[]
for variant in 'ABC':
    parts=[box((0,0,-.29),(2.94,1.52,.48),'soil',.09,1)]
    if variant=='B':
        parts.append(box((0,0,-.055),(3.04,1.64,.23),'sakura_ground',.085,1))
    else:
        parts.append(box((0,0,-.055),(3.04,1.64,.23),'grass',.085,1))
        if variant=='C':parts.append(box((0,.66,.085),(2.87,.18,.11),'pink_light',.035,1))
    for j,p in enumerate([(-1.18,-.54,.085),(.99,-.58,.085),(1.32,.11,.085)]):parts.append(fallen_petal(p,.19 if j!=1 else .16,'pink' if variant=='B' else 'pink_light',.35+j*.75))
    proto=merge(parts,'SpringBlock_SakuraPlatform_'+variant);plate_meshes[variant]=proto.data;plate_protos.append(proto)
plate_mesh=plate_meshes['A']

props_meshes={};prop_protos=[]
for variant in 'ABC':
    parts=[]
    if variant=='A':
        for p,size,key in [((-.78,.38,.43),.20,'petal'),((.78,.39,.31),.16,'pink_light')]:
            parts.append(box((p[0],p[1],.10+(p[2]-.1)*.5),(.055,.055,p[2]-.1),'shrub',0));parts+=sakura_flower(p,(0,-1,.12),size,key)
    elif variant=='B':
        parts=[box((-.87,.38,.19),(.57,.36,.18),'pink_light',.055,1),box((-.52,.40,.16),(.33,.27,.12),'petal',.04,1),box((.77,.36,.17),(.51,.34,.15),'pink',.045,1)]
        for j,p in enumerate([(-1.04,.16,.12),(-.60,.12,.12),(.89,.12,.12)]):parts.append(fallen_petal(p,.20,'petal',j*.73))
    else:
        parts=[box((-.81,.38,.19),(.09,.09,.23),'bark',0),box((-.81,.38,.40),(.49,.36,.35),'pink',.055,1),box((-1.07,.43,.35),(.29,.27,.27),'pink_light',.045,1),box((.78,.38,.18),(.08,.08,.20),'bark',0),box((.78,.38,.35),(.42,.33,.32),'pink_light',.05,1)]
        parts+=sakura_flower((-.81,.18,.43),(0,-1,0),.13,'petal');parts+=sakura_flower((.78,.195,.37),(0,-1,0),.12,'pink')
    proto=merge(parts,'SpringBlock_SakuraProps_'+variant)
    proto.data.update();normals=[(0,0,0)]*len(proto.data.loops)
    for polygon in proto.data.polygons:
        polygon.use_smooth=False
        for li in polygon.loop_indices:normals[li]=tuple(polygon.normal)
    proto.data.normals_split_custom_set(normals);props_meshes[variant]=proto.data;prop_protos.append(proto)
flower_mesh=props_meshes['A']
shrub_proto=merge([fallen_petal((-1.25,-.24,.105),.17,'pink',.3),fallen_petal((1.24,-.25,.105),.16,'petal',-.4)],'SpringBlock_FallenPetals_Shared');shrub_mesh=shrub_proto.data

tree_variants={o.name:'ABC'[i%3] for i,o in enumerate(sorted([o for o in exports if o.name.startswith('Sakura_')],key=lambda o:o.name))}
for o in exports:
    if o.name.startswith('Sakura_'):
        variant=tree_variants[o.name];o.data=tree_meshes[variant];o['tree_variant']=variant
    elif o.name.startswith('Platform_'):
        variant='ABC'[(int(o.name[-2:])-1+int(o.name.split('_')[1][1:]))%3];o.data=plate_meshes[variant];o['platform_variant']=variant;o['walk_surface_z']=.06
    elif o.name.startswith('Flowers_'):
        variant='ABC'[(int(o.name[-2:])-1+int(o.name.split('_')[1][1:]))%3];o.data=props_meshes[variant];o['prop_variant']=variant
    elif o.name.startswith('GrassStones_'):o.data=shrub_mesh
    elif o==body:
        atlas(o.data,'soil')
        for p in o.data.polygons:p.use_smooth=False
    for slot in o.material_slots:slot.link='DATA';slot.material=material
    o['style_revision']='BlockStyle v5 | approval pending';o['future_fbx']=('SpringBlock_SakuraTree_'+o['tree_variant']+'.fbx') if o.name.startswith('Sakura_') else o.name+'.fbx'
for proto in tree_protos+plate_protos+prop_protos+[shrub_proto]:bpy.data.objects.remove(proto,do_unlink=True)
root=body.parent;root.name='SpringBlockStyle_ASSEMBLY | Approval pending'
root['approval_status']='Blender model only. Await confirmation before FBX export / Unity import.'
root['style']='Large softly bevelled cuboids matching player and enemy, geometric blossoms, clean palette.'
accent_coll=bpy.data.collections.new('06 | Separate soil strata accents');scene.collection.children.link(accent_coll)
accent=box((0,0,0),(1.05,.045,.32),'accent',.035,1);accent_mesh=accent.data;bpy.data.objects.remove(accent,do_unlink=True)
for face in range(4):
    angle=face*math.pi/2
    for row,z in enumerate([6.2,15.2,24.2]):
        x=[-.9,.8,-.35][row];p=Vector((x,-4.01,z))
        o=bpy.data.objects.new('SoilStrata_F'+str(face)+'_'+str(row),accent_mesh);accent_coll.objects.link(o);o.parent=root;o.location=(p.x*math.cos(angle)-p.y*math.sin(angle),p.x*math.sin(angle)+p.y*math.cos(angle),p.z);o.rotation_euler.z=angle;o['export_unit']=True;o['future_fbx']='SpringBlock_SoilStrata.fbx';exports.append(o)
# Reserve the complete ledge and a player-height volume above it. Small trees
# are mounted on wall flanks, rather than standing in the landing area.
bpy.context.view_layer.update()
def bounds(o):
    # Transform the actual mesh, avoiding empty corners from a rotated local box.
    matrix=np.array(o.matrix_world);p=np.array([tuple(v.co) for v in o.data.vertices]);p=p@matrix[:3,:3].T+matrix[:3,3];return p.min(axis=0),p.max(axis=0)
platform_objects=[o for o in exports if o.name.startswith('Platform_')]
plates=[bounds(o) for o in platform_objects]
walk_zones=[]
for lo,hi in plates:
    low=lo.copy();high=hi.copy();low[:2]-=.10;high[:2]+=.10;low[2]=hi[2]+.01;high[2]=hi[2]+1.80;walk_zones.append((low,high))
def overlap(a,b,pad=0):return np.all(a[1]+pad>b[0]) and np.all(a[0]-pad<b[1])
for o in [o for o in exports if o.name.startswith('Sakura_')]:
    if '_Ledge_' in o.name:
        face=int(o.name[-1]);angle=face*math.pi/2
        normal=Vector((math.sin(angle),-math.cos(angle),0));tangent=Vector((math.cos(angle),math.sin(angle),0))
        support=min([p for p in platform_objects if p.name.startswith('Platform_F'+str(face)+'_')],key=lambda p:abs(p.location.z-o.location.z))
        side=-1 if face%2==0 else 1
        position=normal*3.97+tangent*(side*3.80);position.z=support.location.z+.12
        direction=normal+tangent*side
        o.location=position;o.rotation_euler.z=math.atan2(direction.y,direction.x)
        o['attachment']='Wall flank, outside landing footprint and headroom.'
    else:
        placements={
            'Sakura_Wall_Front_Lower':(-3.80,-3.97,6.5),'Sakura_Wall_Front_Upper':(-3.80,-3.97,22.0),
            'Sakura_Wall_Back_Lower':(3.80,3.97,6.5),'Sakura_Wall_Back_Upper':(3.80,3.97,22.0),
            'Sakura_Wall_Left_Middle':(-3.97,3.80,14.2),'Sakura_Wall_Right_Middle':(3.97,-3.80,14.2)
        }
        o.location=placements[o.name];o.rotation_euler.z=math.atan2(o.location.y,o.location.x)
bpy.context.view_layer.update()
assert all(not any(overlap(bounds(o),p) for p in plates) for o in exports if o.name.startswith('Sakura_'))
headroom_hits=[o.name for o in exports if o.name.startswith('Sakura_') and any(overlap(bounds(o),zone) for zone in walk_zones)]
assert not headroom_hits,headroom_hits
# Background kit is separate from the gameplay assembly and clearly marked.
backdrop=bpy.data.collections.new('07 | Block landscape and clouds | Separate background assets');scene.collection.children.link(backdrop)
def background_box(name,p,s,key,bevel=.10):
    o=box(p,s,key,bevel,1);o.name=name
    for coll in list(o.users_collection):coll.objects.unlink(o)
    backdrop.objects.link(o);o['background_asset']=True;o['export_unit']=False;return o
for i,(p,s) in enumerate([((-10,8,1.3),(5,5,2.8)),((-8,10,3),(4,4,6)),((9,9,2),(5,4,4)),((12,11,3.2),(4,4,6.4)),((-14,12,.9),(5,5,2))]):background_box('BG_Hill_'+str(i),p,s,'backdrop' if i%2 else 'backdrop_light',.12)
for i,(p,s) in enumerate([((-9,10,21),(3.8,.85,1.0)),((-9.3,10,21.8),(1.8,.85,.9)),((10,13,12),(4,.85,1.0)),((10.6,13,12.8),(1.8,.85,.9))]):background_box('BG_Cloud_'+str(i),p,s,'cloud',.12)
for i,p in enumerate([(-5.2,-2,.4),(-4.6,-3.3,.22),(4.7,1,.35),(3,-4.7,.22)]):background_box('BG_BaseShrub_'+str(i),p,(.8,.7,p[2]*2),'grass_light' if i%2 else 'shrub',.07)
floor=bpy.data.objects.get('Studio ground - exclude')
if floor:
    floor.data.materials[0]=floor.data.materials[0].copy();floor.data.materials[0].node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.68,.84,.48,1)
scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.92,.79,.86,1)
scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value=.55
assert body_vertices==[tuple(v.co) for v in body.data.vertices]
def tris(mesh):mesh.calc_loop_triangles();return len(mesh.loop_triangles)
report={'status':'Blender approval only; Unity and FBX unchanged','source_template_height':30,'body_footprint':[8,8],'environment_triangles':sum(tris(o.data) for o in exports),'tree_triangles':tris(tree_mesh),'platform_triangles':tris(plate_mesh),'flowers_triangles':tris(flower_mesh),'shrubs_triangles':tris(shrub_mesh),'elements':len(exports),'unique_meshes':len({o.data.as_pointer() for o in exports}),'shared_materials':len({slot.material.as_pointer() for o in exports for slot in o.material_slots}),'atlas_resolution':[1024,1024],'albedo_atlases':1,'normal_atlases':1,'bare_dirt_top':True,'walk_surface_z':.06,'variant_b_single_sakura_surface':True,'platform_variants':{v:tris(m) for v,m in plate_meshes.items()},'prop_variants':{v:tris(m) for v,m in props_meshes.items()},'prop_themes':{'A':'Five petal blossom clusters','B':'Fallen blossom petal piles','C':'Low sakura shrubs'},'tree_platform_bounds_overlaps':0,'backdrop_separate':True}
report['tree_variants']={v:{'triangles':tris(m),'instances':sum(1 for k in tree_variants.values() if k==v)} for v,m in tree_meshes.items()}
report['variant_assignments']=tree_variants
report['tree_landing_headroom_overlaps']=0
report['reserved_headroom_meters']=1.8
report['small_tree_attachment']='Wall flank, not on landing surface'
report['crown_dimensions']={v:(np.max([np.array(c)+np.array(s)*.5 for c,s in blocks],axis=0)-np.min([np.array(c)-np.array(s)*.5 for c,s in blocks],axis=0)).tolist() for v,blocks in crowns.items()}
(OUT/'SpringBlockStyle_ModelReport.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
for text in list(bpy.data.texts):bpy.data.texts.remove(text)
text=bpy.data.texts.new('APPROVAL | Spring block style');text.write(json.dumps(report,indent=2)+'\nConcept: ArtSource/EarthTower/Concepts/BlockStyle_Seasons_Concept_v1.png\n')
concept=OUT.parents[1]/'Concepts/BlockStyle_Seasons_Concept_v1.png'
if concept.exists():bpy.data.images.load(str(concept),check_existing=True).pack()
scene.render.engine='CYCLES';scene.cycles.samples=20;scene.cycles.use_denoising=True;scene.render.resolution_percentage=100
scene.camera=bpy.data.objects['Camera | Approval front'];scene.render.resolution_x=1200;scene.render.resolution_y=1600;scene.render.filepath=str(PREVIEW/'SpringBlockStyle_Full.png')
bpy.ops.object.select_all(action='DESELECT');root.select_set(True);bpy.context.view_layer.objects.active=root
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Spring_EarthTower_BlockStyle_v5.blend'))
bpy.ops.render.render(write_still=True)
# Actual modeled details, without using image generation as a substitute for QA.
camera=scene.camera;old=(camera.location.copy(),camera.rotation_euler.copy(),camera.data.ortho_scale)
camera.location=(28,-42,20);target=Vector((0,-1,11));camera.rotation_euler=(target-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.ortho_scale=18
scene.render.resolution_x=1400;scene.render.resolution_y=1400;scene.render.filepath=str(PREVIEW/'SpringBlockStyle_Detail.png');bpy.ops.render.render(write_still=True)
tree=next(o for o in exports if o.name=='Sakura_Wall_Right_Middle');lo,hi=bounds(tree);target=Vector((lo+hi)/2)
camera.location=target+Vector((6,-9,5));camera.rotation_euler=(target-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.ortho_scale=5.8
scene.render.resolution_x=1100;scene.render.resolution_y=1100;scene.render.filepath=str(PREVIEW/'SpringBlockStyle_Tree.png');bpy.ops.render.render(write_still=True)
camera.location, camera.rotation_euler,camera.data.ortho_scale=old
# A separate comparison scene stays outside the actual map/export collection.
review=bpy.data.scenes.new('REVIEW | Sakura A B C');review.render.engine='CYCLES';review.cycles.samples=20;review.cycles.use_denoising=True;review.world=scene.world
for i,(variant,mesh) in enumerate(tree_meshes.items()):
    obj=bpy.data.objects.new('REVIEW | Variant '+variant,mesh);review.collection.objects.link(obj);obj.location=(i*4.0-4,0,0)
    data=bpy.data.curves.new('Variant label '+variant,'FONT');data.body=variant;data.size=.42;data.align_x='CENTER'
    label=bpy.data.objects.new('Label '+variant,data);review.collection.objects.link(label);label.location=(i*4.-2.9,-.9,.04);label.rotation_euler=(math.pi/2,0,0)
for light in [o for o in scene.objects if o.type=='LIGHT']:
    copy=light.copy();review.collection.objects.link(copy)
floor_ref=bpy.data.objects.get('Studio ground - exclude');floor_copy=floor_ref.copy();review.collection.objects.link(floor_copy)
data=bpy.data.cameras.new('Camera | Variant comparison');data.type='ORTHO';data.ortho_scale=14
cam=bpy.data.objects.new(data.name,data);review.collection.objects.link(cam);cam.location=(6,-20,8.5);target=Vector((1.4,0,1.5));cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();review.camera=cam
review.render.resolution_x=1800;review.render.resolution_y=900;review.render.resolution_percentage=100;review.render.image_settings.file_format='PNG';review.render.filepath=str(PREVIEW/'SpringBlockStyle_Variants_ABC.png')
bpy.context.window.scene=review;bpy.ops.render.render(write_still=True)
label_material=bpy.data.materials.new('Review | Dark sakura labels');label_material.use_nodes=True;label_material.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.20,.08,.12,1)
prop_review=bpy.data.scenes.new('REVIEW | Spring prop sets A B C');prop_review.render.engine='CYCLES';prop_review.cycles.samples=20;prop_review.cycles.use_denoising=True;prop_review.world=scene.world
for i,v in enumerate('ABC'):
    for name,mesh in [('Plate',plate_meshes[v]),('Props',props_meshes[v]),('Stones',shrub_mesh)]:
        obj=bpy.data.objects.new('REVIEW | '+v+' '+name,mesh);prop_review.collection.objects.link(obj);obj.location=(i*4.-4,0,.6)
    data=bpy.data.curves.new('Prop label '+v,'FONT');data.body=v;data.size=.38;data.align_x='CENTER';data.materials.append(label_material)
    obj=bpy.data.objects.new('Prop label '+v,data);prop_review.collection.objects.link(obj);obj.location=(i*4.-4,-1.10,.08);obj.rotation_euler=(math.pi/2,0,0)
for light in [o for o in scene.objects if o.type=='LIGHT']:prop_review.collection.objects.link(light.copy())
prop_review.collection.objects.link(floor_copy.copy())
data=bpy.data.cameras.new('Camera | Prop sets');data.type='ORTHO';data.ortho_scale=12.8;cam=bpy.data.objects.new(data.name,data);prop_review.collection.objects.link(cam);cam.location=(2,-15,10);target=Vector((0,0,.65));cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();prop_review.camera=cam
prop_review.render.resolution_x=1800;prop_review.render.resolution_y=900;prop_review.render.resolution_percentage=100;prop_review.render.image_settings.file_format='PNG';prop_review.render.filepath=str(PREVIEW/'SpringBlockStyle_PropSets_ABC.png');bpy.context.window.scene=prop_review;bpy.ops.render.render(write_still=True)
bpy.context.window.scene=scene;scene.camera=camera;scene.render.resolution_x=1200;scene.render.resolution_y=1600;scene.render.filepath=str(PREVIEW/'SpringBlockStyle_Full.png')
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Spring_EarthTower_BlockStyle_v5.blend'))
print('SPRING_BLOCK_APPROVAL_COMPLETE',json.dumps(report))



