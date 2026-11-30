"""Beach-themed Blender approval variant. No FBX or Unity asset writes.
Retains tower/platform geometry and placement; all environment shares one atlas pair.
"""
import bpy
import math
import json
import numpy as np
from pathlib import Path
from mathutils import Vector

OUT=Path(__file__).resolve().parent
PREVIEW=OUT/'Previews'
bpy.ops.wm.open_mainfile(filepath=str(OUT/'Summer_EarthTower_Mobile_Approval.blend'))
scene=bpy.context.scene;bpy.context.view_layer.update()
exports=[o for o in scene.objects if o.type=='MESH' and o.get('export_unit')]
body=bpy.data.objects['EarthBody_8x8x30']
body_before=[tuple(v.co) for v in body.data.vertices]
platforms=sorted([o for o in exports if o.name.startswith('Platform_')],key=lambda o:o.name)
before={o.name:o.matrix_world.copy() for o in platforms}
oldmat=body.data.materials[0]
color=np.array(oldmat.node_tree.nodes['Shared Albedo Atlas'].image.pixels[:],dtype=np.float32).reshape(1024,1024,4)
normal=np.array(oldmat.node_tree.nodes['Shared Tangent Normal Atlas'].image.pixels[:],dtype=np.float32).reshape(1024,1024,4)

# Light sandy soil walls: same continuous geometry, no summit cap or decoration.
uv=body.data.uv_layers.active
for p in body.data.polygons:
    center=sum((uv.data[i].uv for i in p.loop_indices),Vector((0,0)))/len(p.loop_indices)
    x=int(center.x*1024)//128;y=int(center.y*1024)//40
    original=color[y*40+20,x*128+64,:3].copy()
    variation=float(original[0]-.47)*.20
    target=np.array((.70,.53,.34) if p.normal.z>.5 else (.66,.48,.30))+variation
    color[y*40:(y+1)*40,x*128:(x+1)*128,:3]=np.clip(target,0,1)

# Existing platform UVs remain untouched. Recolor the sod to sand and preserve
# the baked edge normal; add subtle sand ripple normal only on the old top area.
region=color[190:350,:,:3]
green=(region[:,:,1]>region[:,:,0]*1.04)&(region[:,:,1]>region[:,:,2]*1.13)
shade=np.clip(region.mean(axis=2)/.40,.70,1.10)
sand=np.array((.91,.80,.59))[None,None,:]*shade[:,:,None]
region[green]=np.clip(sand[green],0,1)
yy,xx=np.mgrid[0:160,0:1024]
ripple=.055*np.cos(xx*.08+np.sin(yy*.12)*1.2)
norm_region=normal[190:350,:,:3]
vectors=norm_region*2-1
vectors[:,:,0]+=ripple*green;vectors/=np.maximum(np.linalg.norm(vectors,axis=2,keepdims=True),1e-6)
norm_region[:]=vectors*.5+.5

# Cool coastal foliage while retaining the shared leaf-vein normal texture.
color[440:994,20:358,1]*=1.06
color[440:994,20:358,2]*=1.60
color[:,:,:3]=np.clip(color[:,:,:3],0,1)

palette={}
for index,(name,rgb) in enumerate([('star',(.97,.42,.23)),('coral',(.16,.68,.73)),('foam',(.96,.98,.94))]):
    x0=16+index*160;y0=356
    color[y0:y0+48,x0:x0+144,:3]=rgb
    normal[y0:y0+48,x0:x0+144,:3]=(.5,.5,1)
    palette[name]=((x0+72)/1024,(y0+24)/1024)
# Unused seed region becomes the shared ridged pearl shell patch.
SHELL=(.72,.64,.98,.96)
x0,y0,x1,y1=[int(v*1024) for v in SHELL]
h,w=y1-y0,x1-x0
u,v=np.meshgrid(np.linspace(0,1,w),np.linspace(0,1,h))
angle=np.arctan2(v+.1,u-.5)
rib=(.5+.5*np.cos(angle*16))**5
height=.010*rib+.010*v
color[y0:y1,x0:x1,:3]=np.array((.96,.88,.76))[None,None,:]*(.92+.08*rib)[:,:,None]
dv,du=np.gradient(height,1/h,1/w)
n=np.stack((-du*.45,-dv*.45,np.ones_like(u)),axis=2);n/=np.linalg.norm(n,axis=2,keepdims=True)
normal[y0:y1,x0:x1,:3]=n*.5+.5

material=bpy.data.materials.new('SummerBeachKit | Shared opaque Albedo + Normal');material.use_nodes=True
nodes=material.node_tree.nodes;shader=nodes.get('Principled BSDF');shader.inputs['Roughness'].default_value=.80
albedo=bpy.data.images.new('SummerBeachKit_Albedo_1024',1024,1024,alpha=False)
normals=bpy.data.images.new('SummerBeachKit_Normal_1024',1024,1024,alpha=False);normals.colorspace_settings.name='Non-Color'
for image,array,filename in [(albedo,color,'SummerBeachKit_Albedo_1024.png'),(normals,normal,'SummerBeachKit_Normal_1024.png')]:
    array[:,:,3]=1;image.pixels.foreach_set(array.reshape(-1));image.update();image.filepath_raw=str(OUT/filename);image.file_format='PNG';image.save();image.pack()
cnode=nodes.new('ShaderNodeTexImage');cnode.name='Shared Albedo Atlas';cnode.image=albedo
nnode=nodes.new('ShaderNodeTexImage');nnode.name='Shared Tangent Normal Atlas';nnode.image=normals
nmap=nodes.new('ShaderNodeNormalMap');nmap.inputs['Strength'].default_value=.65
material.node_tree.links.new(cnode.outputs['Color'],shader.inputs['Base Color'])
material.node_tree.links.new(nnode.outputs['Color'],nmap.inputs['Color']);material.node_tree.links.new(nmap.outputs['Normal'],shader.inputs['Normal'])

def uvrect(rect,u,v):return (rect[0]+(rect[2]-rect[0])*(.02+.96*u),rect[1]+(rect[3]-rect[1])*(.02+.96*v))
class Builder:
    def __init__(self):self.v=[];self.f=[];self.uv=[]
    def face(self,points,coords):
        ids=list(range(len(self.v),len(self.v)+len(points)));self.v.extend(tuple(p) for p in points);self.f.append(ids);self.uv.append(coords)
    def solid(self,points,name):
        u,v=palette[name];self.face(points,[(u+.007*math.cos(math.tau*j/len(points)),v+.006*math.sin(math.tau*j/len(points))) for j in range(len(points))])
    def branch(self,a,b,r):
        a,b=Vector(a),Vector(b);axis=(b-a).normalized();x=axis.cross(Vector((0,1,0))).normalized();y=axis.cross(x)
        ring=[[c+(math.cos(math.tau*j/4)*x+math.sin(math.tau*j/4)*y)*r*(1 if i==0 else .70) for j in range(4)] for i,c in enumerate([a,b])]
        for j in range(4):self.solid([ring[0][j],ring[0][(j+1)%4],ring[1][(j+1)%4],ring[1][j]],'coral')
        self.solid(list(reversed(ring[0])),'coral');self.solid(ring[1],'coral')
    def mesh(self,name):
        mesh=bpy.data.meshes.new(name);mesh.from_pydata(self.v,[],self.f);mesh.update()
        uv=mesh.uv_layers.new(name='SummerBeachAtlasUV')
        for p,coords in zip(mesh.polygons,self.uv):
            for li,xy in zip(p.loop_indices,coords):uv.data[li].uv=xy
        mesh.materials.append(material);return mesh

b=Builder()
# Fan shell rests on the sand, with geometric arch and texture-only fine ribs.
c=Vector((-.83,.20,.085));outer=[]
for j in range(9):
    a=math.pi*j/8
    outer.append(c+Vector((math.cos(a)*.30,math.sin(a)*.31,.045+.035*math.sin(a))))
hinge=c+Vector((0,-.08,.012))
for j in range(8):
    b.face([hinge,outer[j],outer[j+1]],[uvrect(SHELL,.5,.05),uvrect(SHELL,.5+.46*math.cos(math.pi*j/8),.15+.8*math.sin(math.pi*j/8)),uvrect(SHELL,.5+.46*math.cos(math.pi*(j+1)/8),.15+.8*math.sin(math.pi*(j+1)/8))])
    lower0=Vector((outer[j].x,outer[j].y,c.z));lower1=Vector((outer[j+1].x,outer[j+1].y,c.z))
    b.solid([outer[j],lower0,lower1,outer[j+1]],'foam')
    b.solid([c,lower1,lower0],'foam')
# Flattened five-arm starfish: silhouette geometry, no expensive tiny detail.
c=Vector((.27,-.32,.085));outline=[]
for j in range(10):
    a=math.tau*j/10+.3;r=.27 if j%2==0 else .115
    outline.append(c+Vector((math.cos(a)*r,math.sin(a)*r,.008)))
for j in range(10):b.solid([c+Vector((0,0,.055)),outline[j],outline[(j+1)%10]],'star')
b.branch((.87,.34,.07),(.87,.34,.48),.047)
b.branch((.87,.34,.28),(.66,.34,.42),.037)
b.branch((.87,.34,.32),(1.08,.34,.51),.035)
beach=b.mesh('SummerBeach_ShellStarCoral_Shared')

# Reuse foliage footprint at the ledge edge but make sparse sea-grass tufts.
b=Builder()
for j in range(6):
    angle=j*2.39996;a=Vector((math.cos(angle)*.08,math.sin(angle)*.07,.07))
    tip=a+Vector((math.cos(angle)*.17,math.sin(angle)*.14,.23+(j%3)*.08))
    side=Vector((-math.sin(angle),math.cos(angle),0))*.025
    # Keep original summer leaf region: one crease is enough at this size.
    rect=(.02,.43,.35,.97)
    b.face([a-side,tip,a+side],[uvrect(rect,0,0),uvrect(rect,.5,1),uvrect(rect,1,0)])
dune=b.mesh('SummerBeach_SeaGrass_Shared')

assembly=body.parent
for o in exports:
    if o.name.startswith('Sunflowers_'):
        o.data=beach;o.name=o.name.replace('Sunflowers_','BeachProps_');o['future_fbx']=o.name+'.fbx'
    elif o.name.startswith('TropicalLeaves_'):
        o.data=dune;o.name=o.name.replace('TropicalLeaves_','SeaGrass_');o['future_fbx']=o.name+'.fbx'
seen=set()
for o in exports:
    if o.data.as_pointer() not in seen:
        seen.add(o.data.as_pointer());o.data.materials.clear();o.data.materials.append(material)
    for slot in o.material_slots:slot.link='DATA';slot.material=material
    o['season']='SummerBeach'
assembly.name='SummerBeachTower_ASSEMBLY | Select to move all'
assembly['style']='Airy seaside palette, sand ledges, shell/starfish/turquoise coral, palms; bare modular top.'
for coll in bpy.data.collections:
    if coll.name.startswith('04 |'):coll.name='04 | Shell starfish and coral clusters'
    if coll.name.startswith('06 |'):coll.name='06 | Sea grass tufts'

# Lagoon presentation backdrop only; no gameplay water/shader is added.
floor=bpy.data.objects.get('Studio ground - exclude')
if floor:
    floor.name='Studio lagoon - exclude';floor.data.materials[0]=floor.data.materials[0].copy()
    fm=floor.data.materials[0];fm.name='Studio | Clear lagoon'
    fm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.20,.66,.75,1)
    fm.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value=.70
world=scene.world;world.node_tree.nodes['Background'].inputs['Color'].default_value=(.69,.89,.96,1)
world.node_tree.nodes['Background'].inputs['Strength'].default_value=.50
bpy.data.objects['Key | Warm softbox'].data.color=(1,.97,.90)
bpy.data.objects['Fill | Cool softbox'].data.color=(.78,.94,1)
foam=bpy.data.materials.new('Studio | Foam lines');foam.use_nodes=True
foam.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.83,.96,.94,1)
studio=bpy.data.collections['90 | Studio - EXCLUDE FROM FBX']
for i,(ox,oy,length) in enumerate([(-6,-5,5),(5,-4,5),(-5,3,4),(6,4,5)]):
    verts=[];faces=[]
    for j in range(13):
        x=ox+(j/12-.5)*length;y=oy+.20*math.sin(j/12*math.pi*2)
        verts.extend([(x,y-.025,-.055),(x,y+.025,-.055)])
        if j:faces.append((2*j-2,2*j,2*j+1,2*j-1))
    mesh=bpy.data.meshes.new('Studio wave');mesh.from_pydata(verts,[],faces);mesh.materials.append(foam)
    obj=bpy.data.objects.new('Studio foam line '+str(i),mesh);studio.objects.link(obj)

bpy.context.view_layer.update()
assert body_before==[tuple(v.co) for v in body.data.vertices]
for name,matrix in before.items():assert all(abs(a-c)<1e-6 for ra,rc in zip(matrix,bpy.data.objects[name].matrix_world) for a,c in zip(ra,rc))
assert all(o.data.materials[0]==material and len(o.material_slots)==1 and o.material_slots[0].material==material for o in exports)
def tris(m):m.calc_loop_triangles();return len(m.loop_triangles)
report={'theme':'Summer seaside','environment_triangles':sum(tris(o.data) for o in exports),'palm_triangles':tris(next(o for o in exports if o.name.startswith('Palm_')).data),
        'beach_prop_cluster_triangles':tris(beach),'sea_grass_cluster_triangles':tris(dune),'environment_elements':len(exports),
        'material_count':1,'atlas_resolution':[1024,1024],'albedo_atlases':1,'normal_atlases':1,
        'body_geometry_preserved':True,'platform_placements_preserved':True,'bare_top':True,
        'studio_lagoon_is_reference_only':True,'fbx_exported':False,'unity_modified':False,'device_profiled':False}
(OUT/'SummerBeach_ModelReport.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
for text in list(bpy.data.texts):bpy.data.texts.remove(text)
note=bpy.data.texts.new('Summer Beach | Approval notes');note.write(json.dumps(report,indent=2)+'\nOne shared opaque environment material. Studio lagoon/foam and character are excluded from export.\n')
scene.camera=bpy.data.objects['Camera | Approval front'];scene.cycles.samples=20
scene.render.resolution_x=1200;scene.render.resolution_y=1600
scene.render.filepath=str(PREVIEW/'SummerBeach_Approval.png')
detail=bpy.data.objects['Camera | Summer platform detail'];detail.data.ortho_scale=5
target=Vector((1.65,-4.43,7.70));detail.location=target+Vector((4,-8,5));detail.rotation_euler=(target-detail.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Summer_EarthTower_Beach_Approval.blend'))
bpy.ops.render.render(write_still=True)
scene.camera=detail;scene.render.resolution_x=1400;scene.render.resolution_y=1100
scene.render.filepath=str(PREVIEW/'SummerBeach_Detail.png');bpy.ops.render.render(write_still=True)
print('SUMMER_BEACH_COMPLETE',json.dumps(report))
