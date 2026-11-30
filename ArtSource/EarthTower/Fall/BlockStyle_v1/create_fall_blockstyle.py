"""Blender-only approval model matching the approved character-style concept.
No FBX export and no Unity changes. Prior approved Fall sources are preserved.
"""
import bpy, math, json
import numpy as np
from pathlib import Path
from mathutils import Vector, Matrix
OUT=Path(__file__).resolve().parent;OUT.mkdir(parents=True,exist_ok=True)
PREVIEW=OUT/'Previews';PREVIEW.mkdir(exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(OUT.parent/'Fall_EarthTower_Mobile.blend'))
scene=bpy.context.scene;bpy.context.view_layer.update()
lagoon=bpy.data.objects.get('Studio lagoon - exclude')
if lagoon:lagoon.name='Studio ground - exclude'
for o in list(scene.objects):
    if o.name.startswith('Studio foam line'):bpy.data.objects.remove(o,do_unlink=True)
exports=[o for o in scene.objects if o.type=='MESH' and o.get('export_unit')]
body=bpy.data.objects['EarthBody_8x8x30'];body_vertices=[tuple(v.co) for v in body.data.vertices]
palette=[('soil',(0.43, 0.225, 0.14)),('bark',(.39,.20,.12)),('gold',(.98,.66,.10)),('gold_light',(1,.79,.24)),
         ('orange',(.97,.39,.10)),('red',(.83,.23,.12)),('red_dark',(.66,.16,.10)),('cap',(.94,.31,.18)),
         ('cream',(1,.91,.69)),('acorn',(.72,.44,.17)),('acorn_cap',(.42,.26,.13)),('stone',(.67,.47,.29)),
         ('accent',(0.53, 0.29, 0.18)),('cloud',(1,.94,.80)),('backdrop',(.88,.51,.25)),('backdrop_light',(.98,.68,.31))]
color=np.ones((1024,1024,4),np.float32);normal=np.ones_like(color);normal[:,:,:3]=(.5,.5,1)
swatches={}
for i,(name,rgb) in enumerate(palette):
    x=(i%4)*256;y=(i//4)*256;color[y:y+256,x:x+256,:3]=rgb;swatches[name]=((x+128)/1024,(y+128)/1024)
material=bpy.data.materials.new('FallBlockKit | Shared opaque Albedo + Normal');material.use_nodes=True
shader=material.node_tree.nodes.get('Principled BSDF');shader.inputs['Roughness'].default_value=.83
images=[]
for name,array in [('FallBlockKit_Albedo_1024',color),('FallBlockKit_Normal_1024',normal)]:
    image=bpy.data.images.new(name,1024,1024,alpha=False)
    if 'Normal' in name:image.colorspace_settings.name='Non-Color'
    image.pixels.foreach_set(array.reshape(-1));image.update();image.filepath_raw=str(OUT/(name+'.png'));image.file_format='PNG';image.save();image.pack();images.append(image)
c=material.node_tree.nodes.new('ShaderNodeTexImage');c.name='Shared Albedo Atlas';c.image=images[0]
n=material.node_tree.nodes.new('ShaderNodeTexImage');n.name='Shared Tangent Normal Atlas';n.image=images[1]
nm=material.node_tree.nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.65
material.node_tree.links.new(c.outputs['Color'],shader.inputs['Base Color']);material.node_tree.links.new(n.outputs['Color'],nm.inputs['Color']);material.node_tree.links.new(nm.outputs['Normal'],shader.inputs['Normal'])
def atlas(mesh,key):
    mesh.materials.clear();mesh.materials.append(material);uv=mesh.uv_layers.active or mesh.uv_layers.new(name='FallBlockAtlasUV');u,v=swatches[key]
    uv.name='FallBlockAtlasUV'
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

def maple_leaf(p,scale=1,key='red',angle=0):
    # Five broad lobes and a blunt stem: no small serrations or lower spikes.
    contour=[(-.065,-.49),(.065,-.49),(.075,-.18),(.51,-.035),(.25,.18),(.45,.48),(.17,.35),(0,.80),(-.17,.35),(-.45,.48),(-.25,.18),(-.51,-.035),(-.075,-.18)]
    coords=[];faces=[];count=len(contour)
    for dz in [0,.045*scale]:
        for x,y in contour:
            x*=scale;y*=scale;coords.append((p[0]+x*math.cos(angle)-y*math.sin(angle),p[1]+x*math.sin(angle)+y*math.cos(angle),p[2]+dz))
    coords.append((p[0],p[1],p[2]+.075*scale))
    # The back rests against the canopy or platform, so omit hidden bottom faces.
    for j in range(count):
        k=(j+1)%count;faces.extend([(2*count,count+j,count+k),(j,k,count+k,count+j)])
    mesh=bpy.data.meshes.new('Raised block maple leaf');mesh.from_pydata(coords,[],faces);mesh.update();atlas(mesh,key)
    o=bpy.data.objects.new('Maple leaf geometry',mesh);scene.collection.objects.link(o);return o
# Cohesive foliage volumes: no leaf cards or stretched leaf-image stamps.
crowns={
 'A':[((1.20,0,1.96),(1.26,1.20,1.17)),((.85,-.32,1.82),(.92,.94,.86)),((1.60,-.16,1.98),(.90,.99,.95)),((1.15,.24,2.46),(.98,.90,.73)),((.83,.29,2.20),(.85,.88,.85))],
 'B':[((1.20,.03,1.98),(1.14,1.16,1.10)),((.87,-.34,1.97),(.90,.99,.91)),((1.62,-.22,1.85),(.91,.98,.84)),((1.40,.28,2.38),(.98,.95,.78)),((.83,.22,2.30),(.90,.90,.83)),((1.29,-.18,2.65),(.78,.82,.52))],
 'C':[((1.21,0,2.02),(1.28,1.26,1.22)),((.98,-.36,1.77),(.98,.95,.82)),((1.59,-.17,1.91),(.92,1.02,.90)),((.84,.25,2.18),(.95,.94,.90)),((1.27,.09,2.50),(.95,1.00,.65))]
}
# Four solid angular leaves on distinct crown faces; sparse, readable accents.
leaf_specs={
 'A':[(1,(0,-1,0),.44,'gold_light',-.20),(2,(1,0,0),.41,'gold',.34),(3,(0,0,1),.40,'red',-.33),(4,(0,1,0),.40,'red_dark',.22)],
 'B':[(1,(0,-1,0),.43,'gold_light',.32),(2,(1,0,0),.41,'gold',-.23),(5,(0,0,1),.39,'red',.42),(4,(0,1,0),.39,'red_dark',-.15)],
 'C':[(1,(0,-1,0),.44,'gold_light',-.36),(2,(1,0,0),.42,'gold',.17),(4,(0,0,1),.40,'red_dark',.21),(3,(0,1,0),.40,'red',-.31)]
}
tree_meshes={};prototypes=[]
for variant,blocks in crowns.items():
    parts=[branch((0,0,.02),(.60,0,.36),.34),branch((.60,0,.36),(.94,0,1.08),.31),branch((.92,0,1.02),(1.18,0,1.52),.27)]
    keys={'A':['orange','red','red_dark','gold','orange'], 'B':['red','orange','red_dark','orange','gold','gold_light'], 'C':['orange','red_dark','red','gold','gold_light']}[variant]
    for (center,size),key in zip(blocks,keys):parts.append(box(center,size,key,.085,1))
    for block_index,normal,scale,key,angle in leaf_specs[variant]:
        center,size=blocks[block_index];n=Vector(normal);point=Vector(center)+Vector([normal[i]*size[i]*.5 for i in range(3)])+n*.018
        leaf=maple_leaf((0,0,0),scale,key,angle)
        u=Vector((0,0,1)).cross(n)
        if u.length<.001:u=Vector((1,0,0))
        u.normalize();v=n.cross(u).normalized();leaf.rotation_euler=Matrix((u,v,n)).transposed().to_euler();leaf.location=point;parts.append(leaf)
    proto=merge(parts,'FallBlock_MapleTree_'+variant);tree_meshes[variant]=proto.data;prototypes.append(proto)
plate_proto=merge([box((0,0,-.29),(2.94,1.52,.48),'soil',.09,1),box((0,0,-.055),(3.04,1.64,.23),'gold',.085,1)],'FallBlock_Platform_Shared');plate_mesh=plate_proto.data;prototypes.append(plate_proto)

def mushroom(p,scale=1):
    x,y,z=p;parts=[]
    parts.append(box((x,y,z+.19*scale),(.19*scale,.19*scale,.36*scale),'cream',.018*scale,1))
    parts.append(box((x,y,z+.41*scale),(.43*scale,.41*scale,.25*scale),'cap',.065*scale,1))
    for dx,dy in [(-.11,-.09),(.09,.08)]:parts.append(box((x+dx*scale,y+dy*scale,z+.54*scale),(.085*scale,.085*scale,.02*scale),'cream',0))
    return parts

def acorn(p,scale=1):
    x,y,z=p
    return [box((x,y,z+.17*scale),(.24*scale,.25*scale,.31*scale),'acorn',.04*scale,1),box((x,y,z+.32*scale),(.31*scale,.30*scale,.12*scale),'acorn_cap',.025*scale,1),box((x+.015*scale,y,z+.42*scale),(.055*scale,.055*scale,.11*scale),'bark',0)]

props_meshes={}
for variant in 'ABC':
    if variant=='A':parts=mushroom((-.85,.30,.08),1.0)+mushroom((-.51,.32,.08),.64)+[maple_leaf((.45,-.24,.09),.44,'red',-.18)]
    elif variant=='B':parts=acorn((-.88,.30,.08),1.15)+acorn((-.48,.35,.08),.82)+[maple_leaf((.46,-.24,.09),.44,'gold_light',.25)]
    else:parts=mushroom((-.86,.30,.08),.78)+acorn((-.44,.33,.08),.94)+[maple_leaf((.46,-.24,.09),.44,'orange',-.38)]
    proto=merge(parts,'FallBlock_AutumnProps_'+variant);props_meshes[variant]=proto.data;prototypes.append(proto)
shrub_proto=merge([box((1.13,-.27,.13),(.26,.24,.18),'stone',.025,1),box((1.10,.33,.15),(.20,.21,.20),'gold_light',0),box((1.20,.38,.25),(.13,.11,.19),'gold',0)],'FallBlock_DryGrassStones_Shared');shrub_mesh=shrub_proto.data;prototypes.append(shrub_proto)

trees=sorted([o for o in exports if o.name.startswith('Maple_')],key=lambda o:o.name);tree_variants={o.name:'ABC'[i%3] for i,o in enumerate(trees)}
for o in exports:
    if o.name.startswith('Maple_'):o.data=tree_meshes[tree_variants[o.name]];o['tree_variant']=tree_variants[o.name]
    elif o.name.startswith('Platform_'):o.data=plate_mesh
    elif o.name.startswith('AutumnProps_'):
        variant='ABC'[(int(o.name[-2:])-1+int(o.name.split('_')[1][1:]))%3];o.data=props_meshes[variant];o['prop_variant']=variant
    elif o.name.startswith('GrassStones_'):o.data=shrub_mesh
    elif o==body:
        atlas(o.data,'soil')
        for p in o.data.polygons:p.use_smooth=False
    for slot in o.material_slots:slot.link='DATA';slot.material=material
    o['style_revision']='Fall BlockStyle v1 | approval pending';o['future_fbx']=('FallBlock_MapleTree_'+o['tree_variant']+'.fbx') if o.name.startswith('Maple_') else o.name+'.fbx'
for proto in prototypes:bpy.data.objects.remove(proto,do_unlink=True)
root=body.parent;root.name='FallBlockStyle_ASSEMBLY | Approval pending';root['approval_status']='Blender modeling only; FBX and Unity changes wait for confirmation.'
for coll in bpy.data.collections:
    if coll.name.startswith('03 |'):coll.name='03 | Block maple variants A B C'
    elif coll.name.startswith('04 |'):coll.name='04 | Block mushrooms acorns and maple leaves'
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
        placements={'Maple_Wall_Front_Lower':(-3.8,-3.97,6.5),'Maple_Wall_Front_Upper':(-3.8,-3.97,22.),'Maple_Wall_Back_Lower':(3.8,3.97,6.5),'Maple_Wall_Back_Upper':(3.8,3.97,22.),'Maple_Wall_Left_Middle':(-3.97,3.8,12.3),'Maple_Wall_Right_Middle':(3.97,-3.8,12.3)}
        o.location=placements[o.name];o.rotation_euler.z=math.atan2(o.location.y,o.location.x)
bpy.context.view_layer.update()
plate_hits=[o.name for o in trees if any(overlap(bounds(o),p) for p in plates)]
headroom_hits=[o.name for o in trees if any(overlap(bounds(o),z) for z in walk_zones)]
assert not plate_hits,plate_hits
assert not headroom_hits,headroom_hits
backdrop=bpy.data.collections.new('08 | Autumn block landscape | Separate background assets');scene.collection.children.link(backdrop)
def background_box(name,p,s,key,bevel=.10):
    o=box(p,s,key,bevel,1);o.name=name
    for coll in list(o.users_collection):coll.objects.unlink(o)
    backdrop.objects.link(o);o['background_asset']=True;o['export_unit']=False;return o
# Background blocks stay outside the climbing volume. No broad floor in map assets.
for i,(p,s) in enumerate([((-10,8,1.3),(5,5,2.8)),((-8,10,3),(4,4,6)),((9,9,2),(5,4,4)),((12,11,3.2),(4,4,6.4)),((-14,12,.9),(5,5,2))]):background_box('BG_AutumnHill_'+str(i),p,s,'backdrop' if i%2 else 'backdrop_light',.12)
for i,(p,s) in enumerate([((-17,9,21),(3.8,.85,1.0)),((-17.3,9,21.8),(1.8,.85,.9)),((4.5,11,12),(4,.85,1.0)),((5.1,11,12.8),(1.8,.85,.9))]):background_box('BG_Cloud_'+str(i),p,s,'cloud',.12)
for i,p in enumerate([(-5.2,-2,.35),(-4.6,-3.3,.22),(4.7,1,.32),(3,-4.7,.20)]):background_box('BG_AutumnShrub_'+str(i),p,(.7,.65,p[2]*2),'gold' if i%2 else 'orange',.05)
floor=bpy.data.objects['Studio ground - exclude'];floor.data.materials[0]=floor.data.materials[0].copy();floor.data.materials[0].node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.72,.49,.27,1)
scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.98,.77,.59,1);scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value=.55
assert body_vertices==[tuple(v.co) for v in body.data.vertices]
def tris(mesh):mesh.calc_loop_triangles();return len(mesh.loop_triangles)
report={'status':'Blender approval only; no FBX export and no Unity changes','source_height':30,'elements':len(exports),'unique_meshes':len({o.data.as_pointer() for o in exports}),'environment_triangles':sum(tris(o.data) for o in exports),'shared_materials':len({s.material.as_pointer() for o in exports for s in o.material_slots}),'atlas_resolution':[1024,1024],'bare_dirt_top':True,'no_wide_floor_asset':True,'prop_variants':{v:tris(m) for v,m in props_meshes.items()},'tree_platform_overlaps':len(plate_hits),'tree_headroom_overlaps':len(headroom_hits),'reserved_headroom_meters':1.8,'crown_leaf_count_per_tree':4,'crown_leaf_triangles_each':39,'leaf_lobes':5,'leaf_hidden_backfaces_removed':True,'tree_variants':{v:{'triangles':tris(m),'instances':sum(x==v for x in tree_variants.values())} for v,m in tree_meshes.items()}}
(OUT/'FallBlockStyle_ModelReport.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
for text in list(bpy.data.texts):bpy.data.texts.remove(text)
text=bpy.data.texts.new('APPROVAL | Fall block style');text.write(json.dumps(report,indent=2)+'\nReference: ArtSource/EarthTower/Concepts/BlockStyle_Seasons_Concept_v1.png\n')
concept=OUT.parents[1]/'Concepts/BlockStyle_Seasons_Concept_v1.png'
if concept.exists():bpy.data.images.load(str(concept),check_existing=True).pack()
scene.render.engine='CYCLES';scene.cycles.samples=20;scene.cycles.use_denoising=True;scene.render.resolution_percentage=100
camera=bpy.data.objects['Camera | Approval front'];scene.camera=camera;old=(camera.location.copy(),camera.rotation_euler.copy(),camera.data.ortho_scale)
scene.render.resolution_x=1200;scene.render.resolution_y=1600;scene.render.filepath=str(PREVIEW/'FallBlockStyle_Full.png')
bpy.ops.object.select_all(action='DESELECT');root.select_set(True);bpy.context.view_layer.objects.active=root
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Fall_EarthTower_BlockStyle_v1.blend'));bpy.ops.render.render(write_still=True)
camera.location=(28,-42,20);target=Vector((0,-1,11));camera.rotation_euler=(target-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.ortho_scale=18
scene.render.resolution_x=1400;scene.render.resolution_y=1400;scene.render.filepath=str(PREVIEW/'FallBlockStyle_Detail.png');bpy.ops.render.render(write_still=True)
plate=next(o for o in exports if o.name=='Platform_F0_01');target=plate.location+Vector((0,0,.1));camera.location=target+Vector((4,-7,5));camera.rotation_euler=(target-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.ortho_scale=4.3
scene.render.resolution_x=1100;scene.render.resolution_y=900;scene.render.filepath=str(PREVIEW/'FallBlockStyle_Props.png');bpy.ops.render.render(write_still=True)
camera.location,camera.rotation_euler,camera.data.ortho_scale=old
review=bpy.data.scenes.new('REVIEW | Maple A B C');review.render.engine='CYCLES';review.cycles.samples=20;review.cycles.use_denoising=True;review.world=scene.world
label_material=bpy.data.materials.new('Review | Label charcoal');label_material.diffuse_color=(.12,.055,.025,1)
for i,(v,mesh) in enumerate(tree_meshes.items()):
    o=bpy.data.objects.new('REVIEW | Maple '+v,mesh);review.collection.objects.link(o);o.location=(i*4.-4,0,0)
    text_data=bpy.data.curves.new('Label '+v,'FONT');text_data.body=v;text_data.materials.append(label_material);text_data.align_x='CENTER';text_data.size=.42;label=bpy.data.objects.new('Label '+v,text_data);review.collection.objects.link(label);label.location=(i*4.-2.9,-.9,.04);label.rotation_euler=(math.pi/2,0,0)
for light in [o for o in scene.objects if o.type=='LIGHT']:review.collection.objects.link(light.copy())
floor_copy=floor.copy();floor_copy.data=floor.data.copy();floor_copy.data.materials.clear();m=bpy.data.materials.new('Review | Sand');m.diffuse_color=(.70,.49,.30,1);floor_copy.data.materials.append(m);review.collection.objects.link(floor_copy)
data=bpy.data.cameras.new('Camera | Maple comparison');data.type='ORTHO';data.ortho_scale=14;cam=bpy.data.objects.new(data.name,data);review.collection.objects.link(cam);cam.location=(6,-20,8.5);target=Vector((1.4,0,1.3));cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();review.camera=cam
review.render.resolution_x=1800;review.render.resolution_y=900;review.render.resolution_percentage=100;review.render.image_settings.file_format='PNG';review.render.filepath=str(PREVIEW/'FallBlockStyle_Maples_ABC.png');bpy.context.window.scene=review;bpy.ops.render.render(write_still=True)
# Clear standalone prop review: the reference character does not hide the mushrooms/acorns.
prop_review=bpy.data.scenes.new('REVIEW | Autumn prop sets A B C');prop_review.render.engine='CYCLES';prop_review.cycles.samples=20;prop_review.cycles.use_denoising=True;prop_review.world=scene.world
for i,v in enumerate('ABC'):
    for name,mesh in [('Plate',plate_mesh),('Props',props_meshes[v]),('Stones',shrub_mesh)]:
        obj=bpy.data.objects.new('REVIEW | '+v+' '+name,mesh);prop_review.collection.objects.link(obj);obj.location=(i*4.-4,0,.6)
    data=bpy.data.curves.new('Prop label '+v,'FONT');data.body=v;data.size=.38;data.align_x='CENTER';data.materials.append(label_material)
    obj=bpy.data.objects.new('Prop label '+v,data);prop_review.collection.objects.link(obj);obj.location=(i*4.-4,-1.10,.08);obj.rotation_euler=(math.pi/2,0,0)
for light in [o for o in scene.objects if o.type=='LIGHT']:prop_review.collection.objects.link(light.copy())
prop_review.collection.objects.link(floor_copy.copy())
data=bpy.data.cameras.new('Camera | Prop sets');data.type='ORTHO';data.ortho_scale=12.8;cam=bpy.data.objects.new(data.name,data);prop_review.collection.objects.link(cam);cam.location=(2,-15,10);target=Vector((0,0,.65));cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();prop_review.camera=cam
prop_review.render.resolution_x=1800;prop_review.render.resolution_y=900;prop_review.render.resolution_percentage=100;prop_review.render.image_settings.file_format='PNG';prop_review.render.filepath=str(PREVIEW/'FallBlockStyle_PropSets_ABC.png');bpy.context.window.scene=prop_review;bpy.ops.render.render(write_still=True)
bpy.context.window.scene=scene;scene.camera=camera;scene.render.resolution_x=1200;scene.render.resolution_y=1600;scene.render.filepath=str(PREVIEW/'FallBlockStyle_Full.png');bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Fall_EarthTower_BlockStyle_v1.blend'))
print('FALL_BLOCK_APPROVAL_COMPLETE',json.dumps(report))

