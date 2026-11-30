"""Blender-only approval model matching the approved character-style concept.
No FBX export and no Unity changes. Prior approved Summer sources are preserved.
"""
import bpy, math, json
import numpy as np
from pathlib import Path
from mathutils import Vector, Matrix
OUT=Path(__file__).resolve().parent;OUT.mkdir(parents=True,exist_ok=True)
PREVIEW=OUT/'Previews';PREVIEW.mkdir(exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(OUT.parent/'Summer_EarthTower_Beach_Approval.blend'))
scene=bpy.context.scene;bpy.context.view_layer.update()
lagoon=bpy.data.objects.get('Studio lagoon - exclude')
if lagoon:lagoon.name='Studio ground - exclude'
for o in list(scene.objects):
    if o.name.startswith('Studio foam line'):bpy.data.objects.remove(o,do_unlink=True)
exports=[o for o in scene.objects if o.type=='MESH' and o.get('export_unit')]
body=bpy.data.objects['EarthBody_8x8x30'];body_vertices=[tuple(v.co) for v in body.data.vertices]
palette=[('soil',(0.73, 0.57, 0.35)),('bark',(.43,.23,.13)),('sand',(.95,.74,.37)),('sand_light',(1,.84,.54)),
         ('leaf',(.43,.70,.11)),('leaf_light',(.58,.78,.16)),('leaf_dark',(.28,.56,.14)),('coral',(.14,.67,.64)),
         ('coral_light',(.29,.78,.73)),('cream',(1,.92,.77)),('star',(.98,.38,.29)),('stone',(.86,.74,.51)),
         ('accent',(0.8, 0.64, 0.42)),('cloud',(1,.96,.88)),('backdrop',(.91,.73,.43)),('water',(.32,.76,.82))]
color=np.ones((1024,1024,4),np.float32);normal=np.ones_like(color);normal[:,:,:3]=(.5,.5,1)
swatches={}
for i,(name,rgb) in enumerate(palette):
    x=(i%4)*256;y=(i//4)*256;color[y:y+256,x:x+256,:3]=rgb;swatches[name]=((x+128)/1024,(y+128)/1024)
material=bpy.data.materials.new('SummerBlockKit | Shared opaque Albedo + Normal');material.use_nodes=True
shader=material.node_tree.nodes.get('Principled BSDF');shader.inputs['Roughness'].default_value=.83
images=[]
for name,array in [('SummerBlockKit_Albedo_1024',color),('SummerBlockKit_Normal_1024',normal)]:
    image=bpy.data.images.new(name,1024,1024,alpha=False)
    if 'Normal' in name:image.colorspace_settings.name='Non-Color'
    image.pixels.foreach_set(array.reshape(-1));image.update();image.filepath_raw=str(OUT/(name+'.png'));image.file_format='PNG';image.save();image.pack();images.append(image)
c=material.node_tree.nodes.new('ShaderNodeTexImage');c.name='Shared Albedo Atlas';c.image=images[0]
n=material.node_tree.nodes.new('ShaderNodeTexImage');n.name='Shared Tangent Normal Atlas';n.image=images[1]
nm=material.node_tree.nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.65
material.node_tree.links.new(c.outputs['Color'],shader.inputs['Base Color']);material.node_tree.links.new(n.outputs['Color'],nm.inputs['Color']);material.node_tree.links.new(nm.outputs['Normal'],shader.inputs['Normal'])
def atlas(mesh,key):
    mesh.materials.clear();mesh.materials.append(material);uv=mesh.uv_layers.active or mesh.uv_layers.new(name='SummerBlockAtlasUV');u,v=swatches[key]
    uv.name='SummerBlockAtlasUV'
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

def frond(a,b,theta,width,key):
    a,b=Vector(a),Vector(b);axis=(b-a).normalized();tangent=Vector((-math.sin(theta),math.cos(theta),0));thickness=axis.cross(tangent).normalized()
    o=box((a+b)/2,(width,.20,(b-a).length+.09),key,.055,1)
    o.rotation_euler=Matrix((tangent,thickness,axis)).transposed().to_euler();return o
tree_meshes={};prototypes=[]
specs={'A':(5,.0,1.00,.48),'B':(6,.26,.94,.48),'C':(5,-.20,1.04,.46)}
for variant,(count,phase,reach,width) in specs.items():
    parts=[branch((0,0,.02),(.55,0,.35),.34),branch((.55,0,.35),(.90,0,1.26),.30),branch((.88,0,1.20),(1.10,0,2.10),.27)]
    center=Vector((1.12,0,2.12))
    for j in range(count):
        theta=phase+j*math.tau/count
        if variant=='C':theta+=.11*math.sin(j*1.8)
        direction=Vector((math.cos(theta),math.sin(theta),0));r=reach*(1+.05*math.sin(j*2+phase))
        middle=center+direction*.49+Vector((0,0,.22+.035*math.cos(j)))
        tip=center+direction*r+Vector((0,0,-.25-.05*math.sin(j*1.4)))
        parts.append(frond(center,middle,theta,width,'leaf_light' if j%2==0 else 'leaf'))
        parts.append(frond(middle,tip,theta,width*.92,'leaf' if j%3 else 'leaf_dark'))
    parts.append(box((1.12,0,2.24),(.35,.35,.24),'leaf_light',.045,1))
    parts.append(box((1.00,-.16,1.94),(.21,.22,.22),'bark',0));parts.append(box((1.29,.13,1.96),(.19,.20,.21),'bark',0))
    proto=merge(parts,'SummerBlock_PalmTree_'+variant);tree_meshes[variant]=proto.data;prototypes.append(proto)
plate_proto=merge([box((0,0,-.29),(2.94,1.52,.48),'soil',.09,1),box((0,0,-.055),(3.04,1.64,.23),'sand',.085,1)],'SummerBlock_Platform_Shared');plate_mesh=plate_proto.data;prototypes.append(plate_proto)
parts=[]
# Chunky fan-shell ribs, a raised starfish and a simple square-branched coral.
shell_origin=Vector((-.32,.32,.12))
for j in range(5):
    angle=(j-2)*.32;tip=shell_origin+Vector((math.sin(angle)*.40,0,math.cos(angle)*(.40 if j%2 else .36)))
    d=tip-shell_origin;o=box((shell_origin+tip)/2,(.105,.15,d.length+.045),'cream',0);o.rotation_euler=d.to_track_quat('Z','Y').to_euler();parts.append(o)
parts.append(box((-.32,.32,.13),(.43,.19,.10),'cream',.035,1))
star_vertices=[];star_faces=[];center=Vector((.45,-.29,.10));radius=.25
for z in [0,.065]:
    for j in range(10):
        angle=j*math.tau/10+math.pi/2;r=radius if j%2==0 else radius*.46;star_vertices.append(tuple(center+Vector((math.cos(angle)*r,math.sin(angle)*r,z))))
star_vertices.extend([tuple(center+Vector((0,0,.095))),tuple(center)])
for j in range(10):
    k=(j+1)%10;star_faces.extend([(20,10+j,10+k),(21,k,j),(j,k,10+k,10+j)])
star_mesh=bpy.data.meshes.new('Block starfish');star_mesh.from_pydata(star_vertices,[],star_faces);star_mesh.update();atlas(star_mesh,'star')
star=bpy.data.objects.new('Block starfish',star_mesh);scene.collection.objects.link(star);parts.append(star)
parts.extend([box((-1.06,.35,.26),(.17,.18,.40),'coral',.035,1),box((-1.18,.35,.33),(.34,.16,.13),'coral_light',0),box((-.95,.35,.38),(.12,.16,.21),'coral',0)])
props_proto=merge(parts,'SummerBlock_ShellStarCoral_Shared');props_mesh=props_proto.data;prototypes.append(props_proto)
shrub_proto=merge([box((-.95,-.29,.14),(.31,.26,.21),'sand_light',.035,1),box((1.19,-.26,.12),(.24,.23,.18),'stone',0),box((.99,.37,.17),(.16,.17,.26),'leaf_light',0)],'SummerBlock_DuneStones_Shared');shrub_mesh=shrub_proto.data;prototypes.append(shrub_proto)
grass_parts=[]
for j in range(3):
    o=box(((j-1)*.13,0,.20+j*.04),(.11,.09,.36+j*.08),'leaf' if j%2 else 'leaf_light',0);o.rotation_euler.y=(j-1)*.22;grass_parts.append(o)
grass_proto=merge(grass_parts,'SummerBlock_SeaGrass_Shared');grass_mesh=grass_proto.data;prototypes.append(grass_proto)
trees=sorted([o for o in exports if o.name.startswith('Palm_')],key=lambda o:o.name);tree_variants={o.name:'ABC'[i%3] for i,o in enumerate(trees)}
for o in exports:
    if o.name.startswith('Palm_'):o.data=tree_meshes[tree_variants[o.name]];o['tree_variant']=tree_variants[o.name]
    elif o.name.startswith('Platform_'):o.data=plate_mesh
    elif o.name.startswith('BeachProps_'):o.data=props_mesh
    elif o.name.startswith('GrassStones_'):o.data=shrub_mesh
    elif o.name.startswith('SeaGrass_'):o.data=grass_mesh
    elif o==body:
        atlas(o.data,'soil')
        for p in o.data.polygons:p.use_smooth=False
    for slot in o.material_slots:slot.link='DATA';slot.material=material
    o['style_revision']='Summer BlockStyle v1 | approval pending';o['future_fbx']=('SummerBlock_PalmTree_'+o['tree_variant']+'.fbx') if o.name.startswith('Palm_') else o.name+'.fbx'
for proto in prototypes:bpy.data.objects.remove(proto,do_unlink=True)
root=body.parent;root.name='SummerBlockStyle_ASSEMBLY | Approval pending';root['approval_status']='Blender modeling only; FBX and Unity changes wait for confirmation.'
for coll in bpy.data.collections:
    if coll.name.startswith('03 |'):coll.name='03 | Block palm variants A B C'
    elif coll.name.startswith('04 |'):coll.name='04 | Block shells starfish and coral'
accent_coll=bpy.data.collections.new('07 | Soil strata accents');scene.collection.children.link(accent_coll)
accent=box((0,0,0),(1.05,.045,.32),'accent',.035,1);accent_mesh=accent.data;bpy.data.objects.remove(accent,do_unlink=True)
for face in range(4):
    angle=face*math.pi/2
    for row,z in enumerate([6.2,15.2,24.2]):
        x=[-.9,.8,-.35][row];p=Vector((x,-4.01,z));o=bpy.data.objects.new('SoilStrata_F'+str(face)+'_'+str(row),accent_mesh);accent_coll.objects.link(o);o.parent=root;o.location=(p.x*math.cos(angle)-p.y*math.sin(angle),p.x*math.sin(angle)+p.y*math.cos(angle),p.z);o.rotation_euler.z=angle;o['export_unit']=True;exports.append(o)
bpy.context.view_layer.update()
def bounds(o):
    m=np.array(o.matrix_world);p=np.array([tuple(v.co) for v in o.data.vertices]);p=p@m[:3,:3].T+m[:3,3];return p.min(axis=0),p.max(axis=0)
plates=[bounds(o) for o in exports if o.name.startswith('Platform_')]
walk_zones=[]
for lo,hi in plates:
    low=lo.copy();high=hi.copy();low[:2]-=.10;high[:2]+=.10;low[2]=hi[2]+.01;high[2]=hi[2]+1.8;walk_zones.append((low,high))
def overlap(a,b):return np.all(a[1]>b[0]) and np.all(a[0]<b[1])
for o in trees:
    if '_Ledge_' in o.name:
        face=int(o.name[-1]);angle=face*math.pi/2;normal_axis=Vector((math.sin(angle),-math.cos(angle),0));tangent=Vector((math.cos(angle),math.sin(angle),0))
        support=min([p for p in exports if p.name.startswith('Platform_F'+str(face)+'_')],key=lambda p:abs(p.location.z-o.location.z));side=-1 if face%2==0 else 1
        p=normal_axis*3.97+tangent*(side*3.80);p.z=support.location.z+.12;direction=normal_axis+tangent*side;o.location=p;o.rotation_euler.z=math.atan2(direction.y,direction.x);o['attachment']='Wall flank, no landing intrusion'
    else:
        placements={'Palm_Wall_Front_Lower':(-3.8,-3.97,6.5),'Palm_Wall_Front_Upper':(-3.8,-3.97,22.),'Palm_Wall_Back_Lower':(3.8,3.97,6.5),'Palm_Wall_Back_Upper':(3.8,3.97,22.),'Palm_Wall_Left_Middle':(-3.97,3.8,12.3),'Palm_Wall_Right_Middle':(3.97,-3.8,12.3)}
        o.location=placements[o.name];o.rotation_euler.z=math.atan2(o.location.y,o.location.x)
bpy.context.view_layer.update()
plate_hits=[o.name for o in trees if any(overlap(bounds(o),p) for p in plates)]
headroom_hits=[o.name for o in trees if any(overlap(bounds(o),z) for z in walk_zones)]
assert not plate_hits,plate_hits
assert not headroom_hits,headroom_hits
backdrop=bpy.data.collections.new('08 | Block beach clouds and islands | Separate background assets');scene.collection.children.link(backdrop)
def background_box(name,p,s,key,bevel=.10):
    o=box(p,s,key,bevel,1);o.name=name
    for coll in list(o.users_collection):coll.objects.unlink(o)
    backdrop.objects.link(o);o['background_asset']=True;o['export_unit']=False;return o
background_box('BG_Sandbar',(0,0,-.24),(21,18,.38),'sand',.18)
for i,(p,s) in enumerate([((-10,8,1.3),(5,5,2.8)),((-8,10,3),(4,4,6)),((9,9,2),(5,4,4)),((12,11,3.2),(4,4,6.4)),((-14,12,.9),(5,5,2))]):background_box('BG_SandCliff_'+str(i),p,s,'backdrop' if i%2 else 'sand_light',.12)
for i,(p,s) in enumerate([((-17,9,21),(3.8,.85,1.0)),((-17.3,9,21.8),(1.8,.85,.9)),((4.5,11,12),(4,.85,1.0)),((5.1,11,12.8),(1.8,.85,.9))]):background_box('BG_Cloud_'+str(i),p,s,'cloud',.12)
for i,p in enumerate([(-5.2,-2,.25),(-4.6,-3.3,.18),(4.7,1,.30),(3,-4.7,.20)]):background_box('BG_CoralBlock_'+str(i),p,(.6,.55,p[2]*2),'coral' if i%2 else 'coral_light',.05)
floor=bpy.data.objects['Studio ground - exclude'];floor.data.materials[0]=floor.data.materials[0].copy();floor.data.materials[0].node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.22,.64,.72,1)
scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.65,.87,.94,1);scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value=.55
assert body_vertices==[tuple(v.co) for v in body.data.vertices]
def tris(mesh):mesh.calc_loop_triangles();return len(mesh.loop_triangles)
report={'status':'Blender approval only; no FBX export and no Unity changes','source_height':30,'elements':len(exports),'unique_meshes':len({o.data.as_pointer() for o in exports}),'environment_triangles':sum(tris(o.data) for o in exports),'shared_materials':len({s.material.as_pointer() for o in exports for s in o.material_slots}),'atlas_resolution':[1024,1024],'bare_dirt_top':True,'tree_platform_overlaps':len(plate_hits),'tree_headroom_overlaps':len(headroom_hits),'reserved_headroom_meters':1.8,'tree_variants':{v:{'triangles':tris(m),'instances':sum(x==v for x in tree_variants.values())} for v,m in tree_meshes.items()}}
(OUT/'SummerBlockStyle_ModelReport.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
for text in list(bpy.data.texts):bpy.data.texts.remove(text)
text=bpy.data.texts.new('APPROVAL | Summer block style');text.write(json.dumps(report,indent=2)+'\nReference: ArtSource/EarthTower/Concepts/BlockStyle_Seasons_Concept_v1.png\n')
concept=OUT.parents[1]/'Concepts/BlockStyle_Seasons_Concept_v1.png'
if concept.exists():bpy.data.images.load(str(concept),check_existing=True).pack()
scene.render.engine='CYCLES';scene.cycles.samples=20;scene.cycles.use_denoising=True;scene.render.resolution_percentage=100
camera=bpy.data.objects['Camera | Approval front'];scene.camera=camera;old=(camera.location.copy(),camera.rotation_euler.copy(),camera.data.ortho_scale)
scene.render.resolution_x=1200;scene.render.resolution_y=1600;scene.render.filepath=str(PREVIEW/'SummerBlockStyle_Full.png')
bpy.ops.object.select_all(action='DESELECT');root.select_set(True);bpy.context.view_layer.objects.active=root
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Summer_EarthTower_BlockStyle_v1.blend'));bpy.ops.render.render(write_still=True)
camera.location=(28,-42,20);target=Vector((0,-1,11));camera.rotation_euler=(target-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.ortho_scale=18
scene.render.resolution_x=1400;scene.render.resolution_y=1400;scene.render.filepath=str(PREVIEW/'SummerBlockStyle_Detail.png');bpy.ops.render.render(write_still=True)
plate=next(o for o in exports if o.name=='Platform_F0_01');target=plate.location+Vector((0,0,.1));camera.location=target+Vector((4,-7,5));camera.rotation_euler=(target-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.ortho_scale=4.3
scene.render.resolution_x=1100;scene.render.resolution_y=900;scene.render.filepath=str(PREVIEW/'SummerBlockStyle_Props.png');bpy.ops.render.render(write_still=True)
camera.location,camera.rotation_euler,camera.data.ortho_scale=old
review=bpy.data.scenes.new('REVIEW | Palm A B C');review.render.engine='CYCLES';review.cycles.samples=20;review.cycles.use_denoising=True;review.world=scene.world
for i,(v,mesh) in enumerate(tree_meshes.items()):
    o=bpy.data.objects.new('REVIEW | Palm '+v,mesh);review.collection.objects.link(o);o.location=(i*4.-4,0,0)
    text_data=bpy.data.curves.new('Label '+v,'FONT');text_data.body=v;text_data.align_x='CENTER';text_data.size=.42;label=bpy.data.objects.new('Label '+v,text_data);review.collection.objects.link(label);label.location=(i*4.-2.9,-.9,.04);label.rotation_euler=(math.pi/2,0,0)
for light in [o for o in scene.objects if o.type=='LIGHT']:review.collection.objects.link(light.copy())
floor_copy=floor.copy();floor_copy.data=floor.data.copy();floor_copy.data.materials.clear();m=bpy.data.materials.new('Review | Sand');m.diffuse_color=(.76,.64,.40,1);floor_copy.data.materials.append(m);review.collection.objects.link(floor_copy)
data=bpy.data.cameras.new('Camera | Palm comparison');data.type='ORTHO';data.ortho_scale=14;cam=bpy.data.objects.new(data.name,data);review.collection.objects.link(cam);cam.location=(6,-20,8.5);target=Vector((1.4,0,1.3));cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();review.camera=cam
review.render.resolution_x=1800;review.render.resolution_y=900;review.render.resolution_percentage=100;review.render.image_settings.file_format='PNG';review.render.filepath=str(PREVIEW/'SummerBlockStyle_Palms_ABC.png');bpy.context.window.scene=review;bpy.ops.render.render(write_still=True)
bpy.context.window.scene=scene;scene.camera=camera;scene.render.resolution_x=1200;scene.render.resolution_y=1600;scene.render.filepath=str(PREVIEW/'SummerBlockStyle_Full.png');bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Summer_EarthTower_BlockStyle_v1.blend'))
print('SUMMER_BLOCK_APPROVAL_COMPLETE',json.dumps(report))

