"""Summer approval assembly, Blender only. No FBX/Unity writes before approval.
Reuses the approved spring body's geometry, platform transforms and atlas UVs.
New palm/foliage/sunflower meshes use one shared opaque albedo + normal atlas.
"""
import bpy
import math
import json
import numpy as np
from pathlib import Path
from mathutils import Vector

OUT=Path(__file__).resolve().parent
OUT.mkdir(parents=True,exist_ok=True)
PREVIEW=OUT/'Previews'
PREVIEW.mkdir(exist_ok=True)
SOURCE=OUT.parent/'Spring/Spring_EarthTower_Mobile_Atlas_v4.blend'
bpy.ops.wm.open_mainfile(filepath=str(SOURCE))
scene=bpy.context.scene
bpy.context.view_layer.update()
exports=[o for o in scene.objects if o.type=='MESH' and o.get('export_unit')]
body=bpy.data.objects['EarthBody_8x8x30']
body_before=[tuple(v.co) for v in body.data.vertices]
platforms=sorted([o for o in exports if o.name.startswith('Platform_')],key=lambda o:o.name)
platform_matrices={o.name:o.matrix_world.copy() for o in platforms}
oldmat=body.data.materials[0]
old_color=oldmat.node_tree.nodes['Shared Albedo Atlas'].image
old_normal=oldmat.node_tree.nodes['Shared Tangent Normal Atlas'].image
color=np.array(old_color.pixels[:],dtype=np.float32).reshape(1024,1024,4)
normal=np.array(old_normal.pixels[:],dtype=np.float32).reshape(1024,1024,4)
# The bottom palette and platform bake remain unchanged; obsolete sakura UV
# territory above them becomes the summer kit's reusable leaf/seed regions.
color[350:,:,:]=(.16,.46,.19,1)
normal[350:,:,:]=(.5,.5,1,1)

def region(rect,base,kind):
    x0,y0,x1,y1=[int(v*1024) for v in rect]
    h,w=y1-y0,x1-x0
    u,v=np.meshgrid(np.linspace(0,1,w),np.linspace(0,1,h))
    if kind=='leaf':
        vein=np.exp(-((u-.5)/.028)**2)
        ribs=(.5+.5*np.cos(math.tau*(v*11+np.abs(u-.5)*6)))**14
        height=.016*vein+.006*ribs
        shade=.90+.10*(1-np.abs(2*u-1))-.06*ribs+.035*np.sin(v*math.tau)
        rgb=np.array(base)[None,None,:]*shade[:,:,None]
    elif kind=='broad':
        vein=np.exp(-((u-.5)/.035)**2)
        ribs=(.5+.5*np.cos(math.tau*(v*6+np.abs(u-.5)*3)))**10
        height=.022*vein+.007*ribs
        rgb=np.array(base)[None,None,:]*(.87+.13*vein-.055*ribs)[:,:,None]
    elif kind=='bark':
        rings=(.5+.5*np.cos(v*math.tau*9))**12
        grain=.5+.5*np.sin(u*math.tau*13+v*4)
        height=.006*rings+.0015*grain
        rgb=np.array(base)[None,None,:]*(.94-.17*rings+.05*grain)[:,:,None]
    else:
        radius=np.sqrt((u-.5)**2+(v-.5)**2)
        seeds=(.5+.5*np.sin(u*math.tau*19+v*5))*(.5+.5*np.cos(v*math.tau*18-u*4))
        height=.004*seeds+.012*np.maximum(0,1-radius*2)
        rgb=np.array(base)[None,None,:]*(.78+.22*seeds)[:,:,None]
    dv,du=np.gradient(height,1/h,1/w)
    normals=np.stack((-du*.65,-dv*.65,np.ones_like(u)),axis=2)
    normals/=np.linalg.norm(normals,axis=2,keepdims=True)
    color[y0:y1,x0:x1,:3]=np.clip(rgb,0,1)
    normal[y0:y1,x0:x1,:3]=normals*.5+.5

LEAF=(.02,.43,.35,.97)
BROAD=(.39,.43,.68,.97)
BARK=(.72,.43,.98,.57)
SEED=(.72,.64,.98,.96)
region(LEAF,(.21,.50,.10),'leaf')
region(BROAD,(.20,.53,.25),'broad')
region(BARK,(.56,.34,.17),'bark')
region(SEED,(.31,.17,.065),'seed')
palette_colors={'gold':(.98,.72,.10),'gold_dark':(.94,.51,.045),'stem':(.22,.49,.15),
                'coconut':(.60,.37,.15),'bud':(.39,.58,.15),'leaf_light':(.34,.65,.16)}
palette={}
for i,(name,rgb) in enumerate(palette_colors.items()):
    x0=16+i*160;y0=356
    color[y0:y0+48,x0:x0+144,:3]=rgb
    normal[y0:y0+48,x0:x0+144,:3]=(.5,.5,1)
    palette[name]=((x0+72)/1024,(y0+24)/1024)
color[:,:,3]=1;normal[:,:,3]=1

material=bpy.data.materials.new('SummerKit | Shared opaque Albedo + Normal')
material.use_nodes=True
nodes=material.node_tree.nodes;shader=nodes.get('Principled BSDF')
shader.inputs['Roughness'].default_value=.85
albedo=bpy.data.images.new('SummerKit_Albedo_1024',1024,1024,alpha=False)
normals=bpy.data.images.new('SummerKit_Normal_1024',1024,1024,alpha=False)
normals.colorspace_settings.name='Non-Color'
for image,array,filename in [(albedo,color,'SummerKit_Albedo_1024.png'),(normals,normal,'SummerKit_Normal_1024.png')]:
    image.pixels.foreach_set(array.reshape(-1));image.update()
    image.filepath_raw=str(OUT/filename);image.file_format='PNG';image.save();image.pack()
cnode=nodes.new('ShaderNodeTexImage');cnode.name='Shared Albedo Atlas';cnode.image=albedo
nnode=nodes.new('ShaderNodeTexImage');nnode.name='Shared Tangent Normal Atlas';nnode.image=normals
nmap=nodes.new('ShaderNodeNormalMap');nmap.space='TANGENT';nmap.inputs['Strength'].default_value=.70
material.node_tree.links.new(cnode.outputs['Color'],shader.inputs['Base Color'])
material.node_tree.links.new(nnode.outputs['Color'],nmap.inputs['Color'])
material.node_tree.links.new(nmap.outputs['Normal'],shader.inputs['Normal'])

def uvrect(rect,u,v):
    # Inset avoids samples outside the reusable region and leaves mip gutters.
    return (rect[0]+(rect[2]-rect[0])*(.02+.96*u),rect[1]+(rect[3]-rect[1])*(.02+.96*v))

class Builder:
    def __init__(self):self.v=[];self.f=[];self.uv=[]
    def face(self,points,uv):
        indices=list(range(len(self.v),len(self.v)+len(points)))
        self.v.extend(tuple(p) for p in points);self.f.append(tuple(indices));self.uv.append(uv)
    def solid(self,points,name):
        u,v=palette[name]
        self.face(points,[(u+.007*math.cos(math.tau*j/len(points)),v+.006*math.sin(math.tau*j/len(points))) for j in range(len(points))])
    def blade(self,start,end,width,rect=LEAF):
        a,b=Vector(start),Vector(end);axis=b-a
        side=Vector((-axis.y,axis.x,0)).normalized()*width
        if side.length<.001:side=Vector((width,0,0))
        middle=a.lerp(b,.52)
        points=[a,middle-side,b,middle+side]
        ridge=middle+Vector((0,0,.035))
        coords=[(0.5,0),(0,.50),(.5,1),(1,.50)]
        for j in range(4):
            self.face([points[j],points[(j+1)%4],ridge],[uvrect(rect,*coords[j]),uvrect(rect,*coords[(j+1)%4]),uvrect(rect,.5,.5)])
    def mesh(self,name):
        mesh=bpy.data.meshes.new(name);mesh.from_pydata(self.v,[],self.f);mesh.update()
        uv=mesh.uv_layers.new(name='SummerKitAtlasUV')
        for p,coords in zip(mesh.polygons,self.uv):
            for li,xy in zip(p.loop_indices,coords):uv.data[li].uv=xy
        mesh.materials.append(material)
        return mesh

# Single shared palm mesh: curved five-sided trunk, six feathered fronds,
# paired leaflets with geometric ridges, three faceted coconuts.
b=Builder()
trunk=[((0,0,0),.22),((.38,.015,.72),.20),((.93,.035,1.49),.16),((1.52,0,2.45),.12)]
rings=[]
for center,r in trunk:
    c=Vector(center);rings.append([c+Vector((math.cos(math.tau*j/5)*r,math.sin(math.tau*j/5)*r,0)) for j in range(5)])
for row in range(3):
    for j in range(5):
        k=(j+1)%5
        b.face([rings[row][j],rings[row][k],rings[row+1][k],rings[row+1][j]],
               [uvrect(BARK,j/5,row/3),uvrect(BARK,(j+1)/5,row/3),uvrect(BARK,(j+1)/5,(row+1)/3),uvrect(BARK,j/5,(row+1)/3)])
b.solid(list(reversed(rings[0])),'coconut');b.solid(rings[-1],'coconut')
crown=Vector((1.52,0,2.51))
for frond in range(6):
    angle=math.tau*frond/6+.18
    direction=Vector((math.cos(angle),math.sin(angle),0))
    side=Vector((-math.sin(angle),math.cos(angle),0))
    length=1.60+(frond%3)*.12
    def spine(t):return crown+direction*(length*t)+Vector((0,0,.40*math.sin(math.pi*t)-.65*t*t))
    for j in range(3):
        p=spine(j/3);q=spine((j+1)/3)
        b.face([p-side*.025,q-side*.014,q+side*.014,p+side*.025],
               [uvrect(LEAF,.46,j/3),uvrect(LEAF,.46,(j+1)/3),uvrect(LEAF,.54,(j+1)/3),uvrect(LEAF,.54,j/3)])
    for t in [.23,.43,.63,.81]:
        p=spine(t)
        for sign in [-1,1]:
            tip=p+direction*(.30*(1-t)+.15)+side*(sign*(.55-.17*t))+Vector((0,0,-.09))
            b.blade(p-direction*.06,tip,.23*(1-.35*t))
    b.blade(spine(.84),spine(1.04),.19)
for i in range(3):
    c=crown+Vector((math.cos(i*math.tau/3)*.18,math.sin(i*math.tau/3)*.18,-.20))
    r=.13;top=c+Vector((0,0,r));bottom=c-Vector((0,0,r))
    ring=[c+Vector((math.cos(j*math.pi/2)*r,math.sin(j*math.pi/2)*r,0)) for j in range(4)]
    for j in range(4):b.solid([top,ring[j],ring[(j+1)%4]],'coconut');b.solid([bottom,ring[(j+1)%4],ring[j]],'coconut')
palm=b.mesh('Summer_Palm_Shared')

# Upright sunflowers, two per cluster. Petals are opaque geometry; the seed
# relief is sampled from the normal atlas instead of tiny seed meshes.
b=Builder()
for j,(x,height) in enumerate([(-.85,.54),(.76,.70)]):
    y=.35
    b.solid([(x-.018,y,0),(x+.018,y,0),(x+.018,y,height),(x-.018,y,height)],'stem')
    b.solid([(x,y-.018,0),(x,y+.018,0),(x,y+.018,height),(x,y-.018,height)],'stem')
    for sign in [-1,1]:b.blade((x,y,height*.35),(x+sign*.21,y-.035,height*.62),.065,BROAD)
    center=Vector((x,y-.025,height));tangent=Vector((1,0,0));bitangent=Vector((0,.37,.93));front=tangent.cross(bitangent)
    for k in range(9):
        a=math.tau*k/9;axis=tangent*math.cos(a)+bitangent*math.sin(a);side=-tangent*math.sin(a)+bitangent*math.cos(a)
        points=[center+axis*.055,center+axis*.14-side*.055,center+axis*.24,center+axis*.14+side*.055]
        b.solid(points,'gold' if (k+j)%3 else 'gold_dark')
    c=center+front*.009
    for k in range(10):
        a=math.tau*k/10;z=math.tau*(k+1)/10
        p=c+(tangent*math.cos(a)+bitangent*math.sin(a))*.09
        q=c+(tangent*math.cos(z)+bitangent*math.sin(z))*.09
        b.face([c,p,q],[uvrect(SEED,.5,.5),uvrect(SEED,.5+.46*math.cos(a),.5+.46*math.sin(a)),uvrect(SEED,.5+.46*math.cos(z),.5+.46*math.sin(z))])
sunflowers=b.mesh('Summer_Sunflowers_Shared')

# Low-poly broad tropical foliage: three creased, lobed leaves, no alpha cards.
b=Builder()
for j in range(3):
    angle=-.8+j*.72
    direction=Vector((math.cos(angle),math.sin(angle),0));side=Vector((-math.sin(angle),math.cos(angle),0))
    start=Vector((0,0,.06));length=.56+j*.08
    rows=[]
    for step in range(6):
        t=step/5
        c=start+direction*length*t+Vector((0,0,.45*math.sin(t*math.pi*.65)))
        width=(.015+math.sin(math.pi*t)*.20)*(1 if step%2 else .76)
        rows.append((c-side*width,c+Vector((0,0,.028*math.sin(math.pi*t))),c+side*width))
    for step in range(5):
        left,ridge,right=rows[step];nleft,nridge,nright=rows[step+1]
        b.face([left,nleft,nridge,ridge],[uvrect(BROAD,0,step/5),uvrect(BROAD,0,(step+1)/5),uvrect(BROAD,.5,(step+1)/5),uvrect(BROAD,.5,step/5)])
        b.face([ridge,nridge,nright,right],[uvrect(BROAD,.5,step/5),uvrect(BROAD,.5,(step+1)/5),uvrect(BROAD,1,(step+1)/5),uvrect(BROAD,1,step/5)])
broad=b.mesh('Summer_TropicalLeaves_Shared')

trees=[o for o in exports if o.name.startswith('Sakura_')]
for o in trees:
    old=o.data;o.data=palm;o.name=o.name.replace('Sakura_','Palm_')
    o['detail_revision']='Summer mobile palm | shared atlas, creased opaque leaflets'
    o['future_fbx']=o.name+'.fbx'
    if old.users==0:bpy.data.meshes.remove(old)
for o in exports:
    if o.name.startswith('Flowers_'):
        old=o.data;o.data=sunflowers;o.name=o.name.replace('Flowers_','Sunflowers_');o['future_fbx']=o.name+'.fbx'
        if old.users==0:bpy.data.meshes.remove(old)

collection=bpy.data.collections.new('06 | Tropical broad leaves')
assembly=body.parent
assembly.users_collection[0].children.link(collection)
for i,p in enumerate(platforms):
    if i%2:continue
    o=bpy.data.objects.new('TropicalLeaves_'+p.name,broad);collection.objects.link(o)
    o.parent=assembly;o.location=p.location+Vector((0,0,.035));o.rotation_euler=p.rotation_euler.copy()
    # Off to the ledge edge, with the middle left open for the player.
    offset=p.rotation_euler.to_matrix()@Vector((1.06,.25,0))
    o.location+=offset;o.scale=(.85,.85,.85)
    o['export_unit']=True;o['future_fbx']=o.name+'.fbx'

exports=[o for o in scene.objects if o.type=='MESH' and o.get('export_unit')]
seen=set()
for o in exports:
    if o.data.as_pointer() not in seen:
        seen.add(o.data.as_pointer());o.data.materials.clear();o.data.materials.append(material)
    for slot in o.material_slots:slot.link='DATA';slot.material=material
    for p in o.data.polygons:p.material_index=0
    o['season']='Summer'
assembly.name='SummerTower_ASSEMBLY | Select to move all'
assembly['approval_stage']='Blender summer approval only. FBX export and Unity registration wait for approval.'
assembly['style']='Soft angular low poly; palms, broad tropical leaves, sunflowers; bare modular top.'
for coll in bpy.data.collections:
    if coll.name.startswith('03 |'):coll.name='03 | Individual palm trees'
    if coll.name.startswith('04 |'):coll.name='04 | Sunflower clusters'
    if coll.name.startswith('SPRING_TOWER'):coll.name='SUMMER_TOWER | Approval model'

# Studio is a review backdrop only, excluded from environmental export counts.
floor=bpy.data.objects.get('Studio ground - exclude')
if floor:
    floor.data.materials[0]=floor.data.materials[0].copy()
    m=floor.data.materials[0];m.name='Studio | Summer aqua'
    m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.48,.72,.72,1)
world=scene.world;world.node_tree.nodes['Background'].inputs['Color'].default_value=(.61,.81,.85,1)
if bpy.data.objects.get('Rim | Blossom glow'):
    bpy.data.objects['Rim | Blossom glow'].name='Rim | Summer sun'
    bpy.data.objects['Rim | Summer sun'].data.color=(1,.94,.80)

bpy.context.view_layer.update()
assert body_before==[tuple(v.co) for v in body.data.vertices]
for name,matrix in platform_matrices.items():
    assert all(abs(a-c)<1e-6 for ra,rc in zip(matrix,bpy.data.objects[name].matrix_world) for a,c in zip(ra,rc))
assert all(len(o.data.materials)==1 and o.data.materials[0]==material for o in exports)
assert all(o.data.uv_layers.active for o in exports)
def tris(mesh):mesh.calc_loop_triangles();return len(mesh.loop_triangles)
report={'blender':bpy.app.version_string,'season':'Summer','body_dimensions':list(body.dimensions),
        'body_geometry_preserved':True,'platform_placements_preserved':True,'bare_top':True,
        'environment_triangles':sum(tris(o.data) for o in exports),'palm_triangles':tris(palm),
        'sunflower_cluster_triangles':tris(sunflowers),'broadleaf_cluster_triangles':tris(broad),
        'palm_instances':len(trees),'broadleaf_instances':12,'environment_elements':len(exports),
        'unique_environment_meshes':len({o.data.as_pointer() for o in exports}),'environment_materials':1,
        'shared_albedo_atlases':1,'shared_normal_atlases':1,'atlas_resolution':[1024,1024],
        'normal_convention':'Tangent +Y / Non-Color','opaque_geometry':True,
        'fbx_exported':False,'unity_modified':False,'device_profiled':False,
        'elements':[{ 'name':o.name,'mesh':o.data.name,'triangles':tris(o.data),'future_fbx':o.get('future_fbx')} for o in exports]}
(OUT/'Summer_ModelReport.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
for text in list(bpy.data.texts):bpy.data.texts.remove(text)
note=bpy.data.texts.new('Summer | Approval and mobile budget')
note.write(json.dumps({k:v for k,v in report.items() if k!='elements'},indent=2)+'\nAll environment elements share the same two atlas maps and material.\nCharacter and studio are reference-only. No FBX or Unity changes before approval.\nIndependent element meshes and attachment origins are preserved for future export.\n')
scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=True
scene.camera=bpy.data.objects['Camera | Approval front']
scene.render.resolution_x=1200;scene.render.resolution_y=1600
scene.render.image_settings.file_format='PNG';scene.render.filepath=str(PREVIEW/'Summer_Approval.png')
cam=bpy.data.objects['Camera | Sakura flower closeup v2'];cam.name='Camera | Summer palm detail';cam.data.ortho_scale=7
target=Vector((-4.9,-5.3,24.7));cam.location=target+Vector((4,-9,4));cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
plant_cam=cam.copy();plant_cam.data=cam.data.copy();plant_cam.name='Camera | Summer platform detail'
bpy.data.collections['90 | Studio - EXCLUDE FROM FBX'].objects.link(plant_cam)
plant_cam.data.ortho_scale=6
target=Vector((1.65,-4.43,8.0));plant_cam.location=target+Vector((5,-10,4));plant_cam.rotation_euler=(target-plant_cam.location).to_track_quat('-Z','Y').to_euler()
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':area.spaces.active.region_3d.view_perspective='CAMERA'
bpy.ops.object.select_all(action='DESELECT');assembly.select_set(True);bpy.context.view_layer.objects.active=assembly
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Summer_EarthTower_Mobile_Approval.blend'))
bpy.ops.render.render(write_still=True)
scene.camera=cam;scene.render.resolution_x=1400;scene.render.resolution_y=1200
scene.render.filepath=str(PREVIEW/'Summer_Palm_Detail.png');bpy.ops.render.render(write_still=True)
scene.camera=plant_cam
scene.render.filepath=str(PREVIEW/'Summer_Platform_Detail.png');bpy.ops.render.render(write_still=True)
print('SUMMER_APPROVAL_COMPLETE',json.dumps({k:v for k,v in report.items() if k!='elements'}))
