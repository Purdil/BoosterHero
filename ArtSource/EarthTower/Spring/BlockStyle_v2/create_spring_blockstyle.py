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
palette=[('soil',(.65,.38,.24)),('bark',(.43,.23,.13)),('grass',(.48,.68,.12)),('grass_light',(.60,.77,.20)),
         ('pink',(.96,.46,.64)),('pink_light',(1,.64,.76)),('pink_dark',(.86,.32,.50)),('petal',(1,.80,.86)),
         ('cream',(1,.93,.70)),('shrub',(.36,.57,.12)),('stone',(.64,.68,.43)),('accent',(.72,.44,.28)),
         ('cloud',(1,.96,.89)),('backdrop',(.66,.77,.40)),('backdrop_light',(.76,.84,.53))]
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
    mesh.materials.clear();mesh.materials.append(material);uv=mesh.uv_layers.active or mesh.uv_layers.new(name='SpringBlockAtlasUV');u,v=swatches[key]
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
 'A':[((1.03,-.21,2.03),(1.10,.96,.90)),((1.70,.08,2.25),(1.15,1.03,1.03)),((2.24,-.13,2.20),(.94,.91,.92)),((1.35,.04,2.78),(.96,.92,.67)),((2.01,.03,2.78),(.82,.83,.62))],
 'B':[((.70,-.10,2.17),(1.10,.95,.85)),((1.50,.15,2.37),(1.25,.92,.85)),((2.37,-.07,2.28),(1.10,.95,.82)),((1.05,.06,2.83),(.90,.80,.56)),((2.05,.20,2.85),(1.10,.80,.58))],
 'C':[((.95,-.20,1.98),(.85,.95,.85)),((1.45,.12,2.23),(.95,1.05,.95)),((2.00,-.10,2.48),(.90,.87,.88)),((1.17,.04,2.76),(.72,.83,.60)),((1.79,.10,2.97),(.85,.80,.52))]
}
blossoms={
 'A':[((1.10,-.735,2.10),(0,-1,0),.22),((2.72,-.10,2.24),(1,0,0),.21),((1.61,.625,2.40),(0,1,0),.23)],
 'B':[((.90,-.615,2.18),(0,-1,0),.22),((2.96,-.07,2.30),(1,0,0),.21),((1.63,.65,2.38),(0,1,0),.23)],
 'C':[((.97,-.720,2.05),(0,-1,0),.22),((2.49,-.10,2.50),(1,0,0),.21),((1.42,.69,2.24),(0,1,0),.23)]
}
tree_meshes={};tree_protos=[]
for variant,blocks in crowns.items():
    parts=[branch((0,0,.02),(.72,0,.48),.34),branch((.72,0,.48),(1.0,0,1.53),.31),branch((.96,0,1.50),(1.70,0,1.83),.27)]
    keys=['pink_light','pink','pink_dark','pink_light','pink']
    for (center,size),key in zip(blocks,keys):parts.append(box(center,size,key,.095,2))
    for center,normal,size in blossoms[variant]:parts+=flower(center,normal,size)
    proto=merge(parts,'SpringBlock_SakuraTree_'+variant);tree_protos.append(proto);tree_meshes[variant]=proto.data
tree_mesh=tree_meshes['A']
plate_proto=merge([box((0,0,-.29),(2.94,1.52,.48),'soil',.09,1),box((0,0,-.055),(3.04,1.64,.23),'grass',.085,1)],'SpringBlock_Platform_Shared');plate_mesh=plate_proto.data
parts=[]
for p,s in [((-.65,.31,.36),.17),((.56,.30,.28),.14)]:
    parts.append(box((p[0],p[1],p[2]*.55),(.06,.06,p[2]),'shrub',0));parts+=flower(p,(0,-1,.18),s,'petal' if s>.15 else 'cream')
flower_proto=merge(parts,'SpringBlock_LedgeFlowers_Shared');flower_mesh=flower_proto.data
shrub_proto=merge([box((-1.12,.34,.21),(.33,.33,.37),'shrub',.04),box((1.10,.31,.14),(.28,.24,.22),'grass_light',0),box((1.25,-.28,.105),(.23,.24,.15),'stone',0)],'SpringBlock_ShrubsStones_Shared');shrub_mesh=shrub_proto.data
tree_variants={o.name:'ABC'[i%3] for i,o in enumerate(sorted([o for o in exports if o.name.startswith('Sakura_')],key=lambda o:o.name))}
for o in exports:
    if o.name.startswith('Sakura_'):
        variant=tree_variants[o.name];o.data=tree_meshes[variant];o['tree_variant']=variant
    elif o.name.startswith('Platform_'):o.data=plate_mesh
    elif o.name.startswith('Flowers_'):o.data=flower_mesh
    elif o.name.startswith('GrassStones_'):o.data=shrub_mesh
    elif o==body:
        atlas(o.data,'soil')
        for p in o.data.polygons:p.use_smooth=False
    for slot in o.material_slots:slot.link='DATA';slot.material=material
    o['style_revision']='BlockStyle v2 | approval pending';o['future_fbx']=('SpringBlock_SakuraTree_'+o['tree_variant']+'.fbx') if o.name.startswith('Sakura_') else o.name+'.fbx'
for proto in tree_protos+[plate_proto,flower_proto,shrub_proto]:bpy.data.objects.remove(proto,do_unlink=True)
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
# Preserve each platform's surface and placement. Lift small tree roots and place
# wall trees into clear gaps, so the approval image also catches art overlaps.
bpy.context.view_layer.update()
def bounds(o):
    p=np.array([tuple(o.matrix_world@Vector(c)) for c in o.bound_box]);return p.min(axis=0),p.max(axis=0)
plates=[bounds(o) for o in exports if o.name.startswith('Platform_')]
def overlap(a,b,pad=0):return np.all(a[1]+pad>b[0]) and np.all(a[0]-pad<b[1])
for o in [o for o in exports if o.name.startswith('Sakura_')]:
    lo,hi=bounds(o)
    if '_Ledge_' in o.name:
        support=min(plates,key=lambda p:np.linalg.norm((p[0]+p[1]-lo-hi)*.5));delta=support[1][2]+.08-lo[2]
    else:
        delta=0
        if any(overlap((lo,hi),p,.10) for p in plates):
            candidates=[j*.05*s for j in range(1,81) for s in [-1,1]]
            candidates=[d for d in candidates if lo[2]+d>.5 and hi[2]+d<28.7 and not any(overlap((lo+np.array((0,0,d)),hi+np.array((0,0,d))),p,.10) for p in plates)]
            assert candidates,o.name;delta=candidates[0]
    m=o.matrix_world.copy();m.translation.z+=delta;o.matrix_world=m
bpy.context.view_layer.update()
assert all(not any(overlap(bounds(o),p) for p in plates) for o in exports if o.name.startswith('Sakura_'))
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
    floor.data.materials[0]=floor.data.materials[0].copy();floor.data.materials[0].node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.58,.73,.31,1)
scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.92,.79,.86,1)
scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value=.55
assert body_vertices==[tuple(v.co) for v in body.data.vertices]
def tris(mesh):mesh.calc_loop_triangles();return len(mesh.loop_triangles)
report={'status':'Blender approval only; Unity and FBX unchanged','source_template_height':30,'body_footprint':[8,8],'environment_triangles':sum(tris(o.data) for o in exports),'tree_triangles':tris(tree_mesh),'platform_triangles':tris(plate_mesh),'flowers_triangles':tris(flower_mesh),'shrubs_triangles':tris(shrub_mesh),'elements':len(exports),'unique_meshes':len({o.data.as_pointer() for o in exports}),'shared_materials':len({slot.material.as_pointer() for o in exports for slot in o.material_slots}),'atlas_resolution':[1024,1024],'albedo_atlases':1,'normal_atlases':1,'bare_dirt_top':True,'tree_platform_bounds_overlaps':0,'backdrop_separate':True}
report['tree_variants']={v:{'triangles':tris(m),'instances':sum(1 for k in tree_variants.values() if k==v)} for v,m in tree_meshes.items()}
report['variant_assignments']=tree_variants
(OUT/'SpringBlockStyle_ModelReport.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
for text in list(bpy.data.texts):bpy.data.texts.remove(text)
text=bpy.data.texts.new('APPROVAL | Spring block style');text.write(json.dumps(report,indent=2)+'\nConcept: ArtSource/EarthTower/Concepts/BlockStyle_Seasons_Concept_v1.png\n')
concept=OUT.parents[1]/'Concepts/BlockStyle_Seasons_Concept_v1.png'
if concept.exists():bpy.data.images.load(str(concept),check_existing=True).pack()
scene.render.engine='CYCLES';scene.cycles.samples=20;scene.cycles.use_denoising=True;scene.render.resolution_percentage=100
scene.camera=bpy.data.objects['Camera | Approval front'];scene.render.resolution_x=1200;scene.render.resolution_y=1600;scene.render.filepath=str(PREVIEW/'SpringBlockStyle_Full.png')
bpy.ops.object.select_all(action='DESELECT');root.select_set(True);bpy.context.view_layer.objects.active=root
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Spring_EarthTower_BlockStyle_v2.blend'))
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
bpy.context.window.scene=scene;scene.camera=camera;scene.render.resolution_x=1200;scene.render.resolution_y=1600;scene.render.filepath=str(PREVIEW/'SpringBlockStyle_Full.png')
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Spring_EarthTower_BlockStyle_v2.blend'))
print('SPRING_BLOCK_APPROVAL_COMPLETE',json.dumps(report))

