"""Winter mobile kit: snowy evergreen tiers, pinecones, berries and ice crystals."""
import bpy, math, json
import numpy as np
from pathlib import Path
from mathutils import Vector
OUT=Path(__file__).resolve().parent;OUT.mkdir(parents=True,exist_ok=True)
(OUT/'Previews').mkdir(exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(OUT.parent/'Spring/Spring_EarthTower_Mobile_Atlas_v4.blend'))
scene=bpy.context.scene;bpy.context.view_layer.update()
exports=[o for o in scene.objects if o.type=='MESH' and o.get('export_unit')]
body=bpy.data.objects['EarthBody_8x8x30'];before=[tuple(v.co) for v in body.data.vertices]
old=body.data.materials[0]
color=np.array(old.node_tree.nodes['Shared Albedo Atlas'].image.pixels[:],dtype=np.float32).reshape(1024,1024,4)
normal=np.array(old.node_tree.nodes['Shared Tangent Normal Atlas'].image.pixels[:],dtype=np.float32).reshape(1024,1024,4)
for y0,y1 in [(0,164),(190,350)]:
    rgb=color[y0:y1,:,:3]
    green=(rgb[:,:,1]>rgb[:,:,0]*1.04)&(rgb[:,:,1]>rgb[:,:,2]*1.10)
    shade=np.clip(rgb.mean(axis=2)/.42,.82,1.04)
    snow=np.array((.91,.96,1.0))[None,None,:]*shade[:,:,None]
    rgb[green]=np.clip(snow[green],0,1)
# Keep the body a continuous dirt column and its top bare for seasonal stacking.
tiles={(int(v.uv.x*1024)//128,int(v.uv.y*1024)//40) for v in body.data.uv_layers.active.data}
for tx,ty in tiles:
    if ty>=4:continue
    tile=color[ty*40:(ty+1)*40,tx*128:(tx+1)*128,:3]
    shade=np.clip(tile.mean(axis=2)/.42,.85,1.08)
    tile[:]=np.array((.30,.34,.38))*shade[:,:,None]
swatches={}
palette=[('snow',(.94,.98,1)),('snow_shadow',(.66,.81,.88)),('pine',(.11,.31,.27)),('pine_light',(.23,.44,.35)),
         ('ice',(.38,.76,.87)),('berry',(.83,.12,.13)),('cone',(.42,.25,.14)),('twig',(.32,.24,.18))]
for i,(name,rgb) in enumerate(palette):
    x=(i%4)*256;y=384+(i//4)*256
    yy,xx=np.mgrid[0:248,0:248]
    grain=.97+.018*np.sin(xx*.31)*np.sin(yy*.27)
    color[y:y+248,x:x+248,:3]=np.array(rgb)*grain[:,:,None]
    h=.001*np.sin(xx*.25)*np.sin(yy*.22);dy,dx=np.gradient(h)
    n=np.stack((-dx*12,-dy*12,np.ones_like(h)),axis=2);n/=np.linalg.norm(n,axis=2,keepdims=True)
    normal[y:y+248,x:x+248,:3]=n*.5+.5
    swatches[name]=((x+124)/1024,(y+124)/1024)
material=bpy.data.materials.new('WinterKit | Shared opaque Albedo + Normal');material.use_nodes=True
nodes=material.node_tree.nodes;shader=nodes.get('Principled BSDF');shader.inputs['Roughness'].default_value=.83
images=[]
for name,array in [('WinterKit_Albedo_1024',color),('WinterKit_Normal_1024',normal)]:
    image=bpy.data.images.new(name,1024,1024,alpha=False)
    if 'Normal' in name:image.colorspace_settings.name='Non-Color'
    array[:,:,3]=1;image.pixels.foreach_set(array.reshape(-1));image.update();image.filepath_raw=str(OUT/(name+'.png'));image.file_format='PNG';image.save();image.pack();images.append(image)
c=nodes.new('ShaderNodeTexImage');c.name='Shared Albedo Atlas';c.image=images[0]
n=nodes.new('ShaderNodeTexImage');n.name='Shared Tangent Normal Atlas';n.image=images[1]
nm=nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.65
material.node_tree.links.new(c.outputs['Color'],shader.inputs['Base Color']);material.node_tree.links.new(n.outputs['Color'],nm.inputs['Color']);material.node_tree.links.new(nm.outputs['Normal'],shader.inputs['Normal'])
class Builder:
    def __init__(self):self.v=[];self.f=[];self.uv=[]
    def face(self,points,name):
        start=len(self.v);self.v.extend(tuple(p) for p in points);self.f.append(tuple(range(start,len(self.v))))
        u,v=swatches[name];self.uv.append([(u+.07*math.cos(j*math.tau/len(points)),v+.07*math.sin(j*math.tau/len(points))) for j in range(len(points))])
    def crystal(self,c,r,h,name,sides=6):
        c=Vector(c);ring=[c+Vector((math.cos(j*math.tau/sides)*r,math.sin(j*math.tau/sides)*r,0)) for j in range(sides)]
        for j in range(sides):
            self.face([c+Vector((0,0,h)),ring[j],ring[(j+1)%sides]],name)
            self.face([c-Vector((0,0,r*.6)),ring[(j+1)%sides],ring[j]],name)
    def drift(self,c,sx,sy,h):
        c=Vector(c);ring=[c+Vector((math.cos(j*math.tau/8)*sx,math.sin(j*math.tau/8)*sy,.02*math.sin(j*2))) for j in range(8)]
        for j in range(8):
            self.face([c+Vector((-.08*sx,.04*sy,h)),ring[j],ring[(j+1)%8]],'snow')
        self.face(list(reversed(ring)),'snow_shadow')
    def mesh(self,name):
        mesh=bpy.data.meshes.new(name);mesh.from_pydata(self.v,[],self.f);mesh.update();uv=mesh.uv_layers.new(name='WinterKitAtlasUV')
        for p,coords in zip(mesh.polygons,self.uv):
            for li,xy in zip(p.loop_indices,coords):uv.data[li].uv=xy
        mesh.materials.append(material);return mesh
tree=Builder()
source=next(o for o in exports if o.name.startswith('Sakura_'))
bark=source.vertex_groups['BakeBarkVertices'].index
ids={v.index for v in source.data.vertices if any(g.group==bark and g.weight>.5 for g in v.groups)}
for p in source.data.polygons:
    if all(i in ids for i in p.vertices):tree.face([source.data.vertices[i].co for i in p.vertices],'twig')
# Four broader layered evergreen skirts. Snow has its own thickness and rim,
# leaving dark green lower edges visible rather than a white cone recolour.
for tier,(center,radius,height) in enumerate([((1.32,0,1.57),1.18,.82),((1.43,.02,2.06),1.00,.76),((1.55,0,2.52),.77,.69),((1.65,0,2.96),.51,.55)]):
    center=Vector(center);rings=[];segments=10
    for ring,(rr,z) in enumerate([(1,-.06),(.94,.08),(.63,height*.43)]):
        points=[]
        for j in range(segments):
            a=j*math.tau/segments+tier*.17;r=radius*rr*(1+.055*math.sin(j*2.1+tier))
            points.append(center+Vector((math.cos(a)*r,math.sin(a)*r*.78,z+.025*math.sin(j*2+tier))))
        rings.append(points)
    top=center+Vector((-.03,.01,height))
    for j in range(segments):
        k=(j+1)%segments
        tree.face([center-Vector((0,0,.12)),rings[0][k],rings[0][j]],'pine')
        tree.face([rings[0][j],rings[0][k],rings[1][k],rings[1][j]],'pine_light' if j%3 else 'pine')
        tree.face([rings[1][j],rings[1][k],rings[2][k],rings[2][j]],'snow_shadow' if j%4==0 else 'snow')
        tree.face([rings[2][j],rings[2][k],top],'snow')
tree_mesh=tree.mesh('Winter_SnowPine_Shared')
props=Builder()
# Low snow drifts, a pinecone, red winter berries and a small faceted ice cluster.
props.drift((-.90,.25,.09),.36,.24,.17)
props.drift((.26,.39,.08),.23,.14,.10)
props.crystal((.64,.30,.13),.11,.24,'cone',6)
for x,y,z in [(-.30,.22,.14),(-.12,.25,.14),(-.21,.38,.16),(-.38,.36,.16),(-.05,.40,.16)]:props.crystal((x,y,z),.075,.075,'berry',4)
for x,y in [(-.42,.28),(-.03,.30)]:
    props.face([(x-.15,y,.09),(x,y-.07,.11),(x+.15,y,.13),(x,y+.07,.11)],'pine_light')
for x,y,h in [(.90,-.31,.35),(1.10,-.25,.23)]:props.crystal((x,y,.09),.075,h,'ice',5)
for x,h in [(-.65,-.35),(.72,-.48)]:props.crystal((x,-.77,-.37),.065,h,'ice',4)
props_mesh=props.mesh('Winter_SnowConeBerriesIce_Shared')
for o in exports:
    if o.name.startswith('Sakura_'):o.data=tree_mesh;o.name=o.name.replace('Sakura_','SnowPine_')
    elif o.name.startswith('Flowers_'):o.data=props_mesh;o.name=o.name.replace('Flowers_','WinterProps_')
    o.data.materials.clear();o.data.materials.append(material)
    for slot in o.material_slots:slot.link='DATA';slot.material=material
    for p in o.data.polygons:p.material_index=0
    o['season']='Winter';o['future_fbx']=o.name+'.fbx'
# Small snow-covered shelves and icicles break up the bare wall between ledges.
wall_snow=Builder();wall_snow.drift((0,-.10,0),.82,.25,.16)
for x,h in [(-.43,-.34),(.28,-.48)]:wall_snow.crystal((x,-.24,-.05),.065,h,'ice',4)
snow_mesh=wall_snow.mesh('Winter_WallSnow_Shared')
for face in range(4):
    plate=bpy.data.objects['Platform_F'+str(face)+'_01']
    tangent=plate.rotation_euler.to_matrix()@Vector((1,0,0));center=plate.location.copy();center.z=0;center-=tangent*center.dot(tangent);center*=4.02/center.length
    for index,z in enumerate([6.5+face*.65,19.0+face*.65]):
        o=bpy.data.objects.new('WallSnow_F'+str(face)+'_'+str(index),snow_mesh);scene.collection.objects.link(o);o.parent=body.parent;o.rotation_euler=plate.rotation_euler.copy();o.location=center+tangent*((-.9 if index==0 else .9));o.location.z=z;o['export_unit']=True;o['season']='Winter';exports.append(o)
root=body.parent;root.name='WinterTower_ASSEMBLY | Select to move all'
bpy.context.view_layer.update()
def bounds(o):
    p=np.array([tuple(o.matrix_world@Vector(c)) for c in o.bound_box]);return p.min(axis=0),p.max(axis=0)
plates=[bounds(o) for o in exports if o.name.startswith('Platform_')]
def overlap(a,b,pad=0):return np.all(a[1]+pad>b[0]) and np.all(a[0]-pad<b[1])
for tree in [o for o in exports if o.name.startswith('SnowPine_')]:
    if '_Wall_' in tree.name:tree.scale*=.88
    bpy.context.view_layer.update();lo,hi=bounds(tree)
    if '_Ledge_' in tree.name:
        support=min(plates,key=lambda p:np.linalg.norm((p[0]+p[1]-lo-hi)*.5));delta=support[1][2]+.10-lo[2]
    else:
        delta=0
        if any(overlap((lo,hi),p,.12) for p in plates):
            candidates=[j*.05*s for j in range(1,81) for s in [-1,1]]
            candidates=[d for d in candidates if lo[2]+d>.5 and hi[2]+d<28 and not any(overlap((lo+np.array((0,0,d)),hi+np.array((0,0,d))),p,.12) for p in plates)]
            assert candidates,tree.name
            delta=candidates[0]
    matrix=tree.matrix_world.copy();matrix.translation.z+=delta;tree.matrix_world=matrix
bpy.context.view_layer.update()
for coll in bpy.data.collections:
    if coll.name.startswith('03 |'):coll.name='03 | Snow-covered evergreen trees'
    if coll.name.startswith('04 |'):coll.name='04 | Snow pinecones berries ice'
scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.64,.77,.86,1)
floor=bpy.data.objects.get('Studio ground - exclude')
if floor:
    floor.data.materials[0]=floor.data.materials[0].copy();floor.data.materials[0].node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.62,.75,.81,1)
assert before==[tuple(v.co) for v in body.data.vertices]
def tris(mesh):mesh.calc_loop_triangles();return len(mesh.loop_triangles)
report={'tree_triangles':tris(tree_mesh),'props_triangles':tris(props_mesh),'base_environment_triangles':sum(tris(o.data) for o in exports),'elements':len(exports),'shared_materials':1,'atlas_resolution':[1024,1024],'albedo_atlases':1,'normal_atlases':1,'bare_dirt_top':True}
(OUT/'Winter_ModelReport.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
for text in list(bpy.data.texts):bpy.data.texts.remove(text)
scene.render.engine='CYCLES';scene.cycles.samples=20;scene.cycles.use_denoising=True
scene.camera=bpy.data.objects['Camera | Approval front'];scene.render.resolution_x=1000;scene.render.resolution_y=1400;scene.render.filepath=str(OUT/'Previews/Winter_Kit.png')
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Winter_EarthTower_Mobile.blend'))
bpy.ops.render.render(write_still=True)
print('WINTER_COMPLETE',json.dumps(report))
