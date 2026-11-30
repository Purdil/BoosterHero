"""Bake sakura detail onto a shared opaque low-poly tree, simplify ledge flowers.
No Unity changes. All existing assembly placements and export origins remain.
"""
import bpy
import math
import json
import numpy as np
from pathlib import Path
from mathutils import Vector, Matrix

OUT=Path(__file__).resolve().parent
PREVIEW=OUT/'Previews'
bpy.ops.wm.open_mainfile(filepath=str(OUT/'Spring_EarthTower_SakuraDetail_v2.blend'))
scene=bpy.context.scene
bpy.context.view_layer.update()
trees=sorted([o for o in bpy.data.objects if o.type=='MESH' and o.name.startswith('Sakura_')],key=lambda o:o.name)
def tris(mesh):
    mesh.calc_loop_triangles()
    return len(mesh.loop_triangles)
old_total=sum(tris(o.data) for o in scene.objects if o.type=='MESH' and o.get('export_unit'))
old_tree=tris(trees[0].data)
transforms={o.name:o.matrix_world.copy() for o in scene.objects if o.get('export_unit')}

class MeshBuilder:
    def __init__(self):self.v=[];self.f=[];self.uv=[]
    def face(self,ids,uv):self.f.append(tuple(ids));self.uv.append(uv)
    def sphere(self,center,scale,tile):
        cx,cy,cz=center
        sx,sy,sz=scale
        start=len(self.v)
        segments=12;rings=6
        # Duplicate seam/pole vertices intentionally for an unambiguous texture UV.
        for y in range(rings+1):
            phi=math.pi*y/rings
            for x in range(segments+1):
                theta=math.tau*x/segments
                self.v.append((cx+sx*math.sin(phi)*math.cos(theta),cy+sy*math.sin(phi)*math.sin(theta),cz+sz*math.cos(phi)))
        def uv(x,y):return ((tile%4+.045+.91*x/segments)/4,(tile//4+.045+.91*(1-y/rings))/2)
        for y in range(rings):
            for x in range(segments):
                a=start+y*(segments+1)+x;b=a+1;c=b+segments+1;d=a+segments+1
                if y==0:self.face((d,c,a),(uv(x,y+1),uv(x+1,y+1),uv(x,y)))
                elif y==rings-1:self.face((c,b,a),(uv(x+1,y+1),uv(x+1,y),uv(x,y)))
                else:self.face((d,c,b,a),(uv(x,y+1),uv(x+1,y+1),uv(x+1,y),uv(x,y)))
    def branch(self,a,b,r1,r2):
        a,b=Vector(a),Vector(b)
        z=(b-a).normalized();x=z.cross(Vector((0,1,0))).normalized();y=z.cross(x)
        start=len(self.v)
        for center,r in [(a,r1),(b,r2)]:
            for j in range(7):
                q=math.tau*j/7
                self.v.append(tuple(center+r*(math.cos(q)*x+math.sin(q)*y)))
        swatch=(.94,.75)
        for j in range(7):self.face((start+j,start+(j+1)%7,start+7+(j+1)%7,start+7+j),(swatch,)*4)
        self.face(tuple(start+j for j in reversed(range(7))),(swatch,)*7)
        self.face(tuple(start+7+j for j in range(7)),(swatch,)*7)
    def mesh(self,name):
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(self.v,[],self.f);mesh.update()
        uv=mesh.uv_layers.new(name='MobileAtlasUV')
        for p,coords in zip(mesh.polygons,self.uv):
            for index,coord in zip(p.loop_indices,coords):uv.data[index].uv=coord
        return mesh

b=MeshBuilder()
forks=[((0,0,0),(.68,0,.5),.23,.185),((.68,0,.5),(1.30,.03,1.26),.185,.125),
       ((1.30,.03,1.26),(1.57,0,2.05),.125,.06),((.82,0,.68),(.57,-.55,1.52),.12,.045),
       ((1.2,.02,1.12),(1.95,.52,1.78),.105,.038),((1.50,0,1.82),(2.10,-.30,2.39),.075,.028)]
for a,c,r1,r2 in forks:b.branch(a,c,r1,r2)
lobes=[(.61,-.57,1.91),(1.05,-.37,2.40),(1.59,.10,2.64),(2,.55,2.17),
       (2.29,-.25,2.66),(1.63,-.61,2.16),(2.10,.10,2.92)]
for i,c in enumerate(lobes):b.sphere(c,(.55,.51,.48),i)
lowmesh=b.mesh('Sakura_Mobile_Shared_LOD0')

# Bake in an isolated temporary scene so tower walls cannot affect rays or AO.
bakescene=bpy.data.scenes.new('Sakura atlas bake')
bakescene.render.engine='CYCLES';bakescene.cycles.samples=16
bpy.context.window.scene=bakescene
source=bpy.data.objects.new('Bake high',trees[-1].data.copy())
bakescene.collection.objects.link(source)
target=bpy.data.objects.new('Bake low',lowmesh)
bakescene.collection.objects.link(target)
atlas=bpy.data.images.new('Sakura_Mobile_Atlas_1024',width=1024,height=1024,alpha=False)
atlas.generated_color=(.65,.22,.35,1)
m=bpy.data.materials.new('Sakura Mobile | Shared opaque atlas')
m.use_nodes=True
shader=m.node_tree.nodes.get('Principled BSDF')
shader.inputs['Roughness'].default_value=.85
tex=m.node_tree.nodes.new('ShaderNodeTexImage');tex.image=atlas
m.node_tree.nodes.active=tex
lowmesh.materials.append(m)
for o in bakescene.objects:o.select_set(False)
source.select_set(True);target.select_set(True);bpy.context.view_layer.objects.active=target
bakescene.render.bake.use_selected_to_active=True
bakescene.render.bake.cage_extrusion=.42
bakescene.render.bake.max_ray_distance=1.0
bakescene.render.bake.margin=10
bakescene.render.bake.use_pass_direct=False
bakescene.render.bake.use_pass_indirect=False
bakescene.render.bake.use_pass_color=True
bpy.ops.object.bake(type='DIFFUSE')
color=np.array(atlas.pixels[:],dtype=np.float32).reshape(1024,1024,4)
ao=bpy.data.images.new('Sakura bake AO',width=1024,height=1024,alpha=False)
tex.image=ao
bpy.ops.object.bake(type='AO')
ao_pixels=np.array(ao.pixels[:],dtype=np.float32).reshape(1024,1024,4)
color[:,:,:3]*=(.55+.45*ao_pixels[:,:,:3])
# Reserve a solid bark swatch in the unused eighth tile. No transparent cards.
color[544:990,800:1010,:3]=(.22,.091,.036)
color[:,:,3]=1
atlas.pixels.foreach_set(color.reshape(-1));atlas.update()
tex.image=atlas
m.node_tree.links.new(tex.outputs['Color'],shader.inputs['Base Color'])
atlas.filepath_raw=str(OUT/'Sakura_Mobile_Atlas_1024.png')
atlas.file_format='PNG';atlas.save();atlas.pack()

bpy.context.window.scene=scene
for o in trees:
    old=o.data;o.data=lowmesh
    o['detail_revision']='mobile v3 | 1024 baked color+AO, shared mesh, one opaque material'
    if 'blossom_count' in o:del o['blossom_count']
    if old.users==0:bpy.data.meshes.remove(old)
bpy.data.objects.remove(source,do_unlink=True)
bpy.data.objects.remove(target,do_unlink=True)
bpy.data.scenes.remove(bakescene)
bpy.data.images.remove(ao)

# Ground flowers are tiny on screen: replace closed petals/stamens/stems with
# two-sided geometry on one small shared cluster (opaque, no alpha overdraw).
fv=[];ff=[];fmi=[]
def face(points,mi,two_sided=False):
    ids=list(range(len(fv),len(fv)+len(points)));fv.extend(points);ff.append(tuple(ids));fmi.append(mi)
    # Opaque material renders both sides; duplicate coplanar faces would self-shadow.
for j in range(5):
    x=-1.0+j*.5;y=.32+(j%2)*.13;h=.18+(j%3)*.035
    face([(x-.015,y,0),(x+.015,y,0),(x+.015,y,h),(x-.015,y,h)],0,True)
    for p in range(5):
        a=math.tau*p/5;u=Vector((math.cos(a),math.sin(a),0));v=Vector((-math.sin(a),math.cos(a),0));c=Vector((x,y,h))
        points=[c+u*.025,c+u*.11+v*.045,c+u*.16,c+u*.11-v*.045]
        face([tuple(q) for q in points],1+j%2,True)
    face([(x-.027,y-.027,h+.004),(x+.027,y-.027,h+.004),(x+.027,y+.027,h+.004),(x-.027,y+.027,h+.004)],3,True)
flowers=bpy.data.meshes.new('Flowers_Mobile_Shared');flowers.from_pydata(fv,[],ff);flowers.update()
for name in ['Grass | Blade shade','Sakura | Pale','Sakura | Petal light','Flower | Warm yellow']:
    flowers.materials.append(bpy.data.materials[name])
for p,i in zip(flowers.polygons,fmi):p.material_index=i
for o in list(scene.objects):
    if o.type=='MESH' and o.name.startswith('Flowers_F'):
        old=o.data;o.data=flowers
        if old.users==0:bpy.data.meshes.remove(old)

bpy.context.view_layer.update()
for name,matrix in transforms.items():assert all(abs(a-b)<1e-6 for rowa,rowb in zip(matrix,bpy.data.objects[name].matrix_world) for a,b in zip(rowa,rowb))
new_total=sum(tris(o.data) for o in scene.objects if o.type=='MESH' and o.get('export_unit'))
report={'before_total_triangles':old_total,'after_total_triangles':new_total,'before_tree_triangles':old_tree,
        'after_tree_triangles':tris(lowmesh),'tree_instances':len(trees),'shared_tree_meshes':len({o.data.as_pointer() for o in trees}),
        'tree_material_slots':len(lowmesh.materials),'atlas_size':[1024,1024],'opaque':True,
        'flower_cluster_triangles':tris(flowers),'assembly_transforms_preserved':True,
        'device_profiled':False,'fbx_exported':False,'unity_modified':False}
(OUT/'Mobile_v3_Report.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
scene.camera=bpy.data.objects['Camera | Approval front']
scene.render.resolution_x=1200;scene.render.resolution_y=1600;scene.cycles.samples=24
scene.render.filepath=str(PREVIEW/'Spring_Mobile_v3.png')
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Spring_EarthTower_Mobile_v3.blend'))
bpy.ops.render.render(write_still=True)
scene.camera=bpy.data.objects['Camera | Sakura flower closeup v2']
scene.render.resolution_x=1400;scene.render.resolution_y=1200
scene.render.filepath=str(PREVIEW/'Spring_Mobile_Closeup_v3.png')
bpy.ops.render.render(write_still=True)
print('MOBILE_V3_COMPLETE',json.dumps(report))
