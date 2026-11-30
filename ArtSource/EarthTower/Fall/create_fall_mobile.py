"""Autumn mobile kit. Source props remain separate for FBX and 50m map assembly."""
import bpy
import math
import json
import numpy as np
from pathlib import Path
from mathutils import Vector
from mathutils.geometry import intersect_ray_tri

OUT=Path(__file__).resolve().parent;OUT.mkdir(parents=True,exist_ok=True)
PREVIEW=OUT/'Previews';PREVIEW.mkdir(exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(OUT.parent/'Spring/Spring_EarthTower_Mobile_Atlas_v4.blend'))
scene=bpy.context.scene;bpy.context.view_layer.update()
exports=[o for o in scene.objects if o.type=='MESH' and o.get('export_unit')]
body=bpy.data.objects['EarthBody_8x8x30'];original_vertices=[tuple(v.co) for v in body.data.vertices]
oldmat=body.data.materials[0]
color=np.array(oldmat.node_tree.nodes['Shared Albedo Atlas'].image.pixels[:],dtype=np.float32).reshape(1024,1024,4)
normal=np.array(oldmat.node_tree.nodes['Shared Tangent Normal Atlas'].image.pixels[:],dtype=np.float32).reshape(1024,1024,4)
# Dry golden sod and grass replace fresh green; preserve original baked edges.
for y0,y1 in [(0,164),(190,350)]:
    patch=color[y0:y1,:,:3]
    green=(patch[:,:,1]>patch[:,:,0]*1.04)&(patch[:,:,1]>patch[:,:,2]*1.10)
    shade=np.clip(patch.mean(axis=2)/.4,.65,1.08)
    dry=np.array((.74,.51,.21))[None,None,:]*shade[:,:,None]
    patch[green]=np.clip(dry[green],0,1)

# Copper soil, ochre turf and warm stones keep the kit recognizably autumnal.
for uv in body.data.uv_layers.active.data:
    tx=int(uv.uv.x*1024)//128;ty=int(uv.uv.y*1024)//40
    if ty>=4:continue
    tile=color[ty*40:(ty+1)*40,tx*128:(tx+1)*128,:3]
    shade=np.clip(tile.mean(axis=2)/.42,.78,1.12)
    tile[:]=np.clip(np.array((.57,.32,.16))*shade[:,:,None],0,1)
patch=color[:164,:,:3]
cool=(patch[:,:,2]>patch[:,:,0]*1.04)&(patch[:,:,2]>patch[:,:,1]*.97)
shade=np.clip(patch.mean(axis=2)/.5,.65,1.15)
patch[cool]=(np.array((.58,.45,.30))[None,None,:]*shade[:,:,None])[cool]
patch=color[190:350,:,:3]
gold=(patch[:,:,0]>patch[:,:,1]*1.08)&(patch[:,:,1]>patch[:,:,2]*1.3)
patch[gold]*=np.array((1.02,.88,.74))
patch[:]=np.clip(patch,0,1)

# Layered five-lobed maple leaf motifs with tangent-space veins and relief.
polygon=[(0,-.72),(.10,-.23),(.44,-.32),(.32,-.05),(.72,.16),(.48,.25),(.55,.60),(.22,.45),(0,1),(-.22,.45),(-.55,.60),(-.48,.25),(-.72,.16),(-.32,-.05),(-.44,-.32),(-.10,-.23)]
yy,xx=np.mgrid[0:64,0:64];x=(xx-32)/30;y=(yy-29)/30
for row in range(10):
    for col in range(16):
        y0=379+row*64;x0=col*64
        if y0>=1004:continue
        angle=((row*7+col*3)%9-4)*.13
        u=x*math.cos(angle)+y*math.sin(angle);v=-x*math.sin(angle)+y*math.cos(angle)
        inside=np.zeros((64,64),dtype=bool)
        for i in range(len(polygon)):
            ax,ay=polygon[i];bx,by=polygon[(i+1)%len(polygon)]
            inside^=((ay>v)!=(by>v))&(u<(bx-ax)*(v-ay)/(by-ay+1e-9)+ax)
        # Broad saturated canopy colours remain legible after mipmapping.
        # Deliberate central/side veins replace the noisy repeated stripe shading.
        vein=np.exp(-(u/.024)**2)*(v>-.48)
        side_veins=np.zeros_like(u)
        for slope,offset in [(1.0,-.12),(.50,.13),(.22,.37)]:
            side_veins=np.maximum(side_veins,np.exp(-((v-offset-slope*np.abs(u))/.022)**2)*(np.abs(u)<.56))
        veins=np.maximum(vein,side_veins)
        edge=inside & (~np.roll(inside,1,0)|~np.roll(inside,-1,0)|~np.roll(inside,1,1)|~np.roll(inside,-1,1))
        height=inside*(.010+.003*veins)
        dv,du=np.gradient(height,1/64,1/64)
        n=np.stack((-du*.36,-dv*.36,np.ones_like(u)),axis=2);n/=np.linalg.norm(n,axis=2,keepdims=True)
        rgb=np.empty((64,64,3))
        backgrounds=[(.92,.25,.025),(.98,.36,.018),(.84,.12,.018),(.98,.43,.025)]
        rgb[:]=backgrounds[(row+col)%4]
        palette=[(1.0,.72,.045),(.96,.065,.012),(1.0,.55,.018),(1.0,.80,.08)]
        leaf=np.array(palette[(row+col)%4])[None,None,:]*(.96+.04*veins)[:,:,None]
        rgb[inside]=leaf[inside]
        rgb[edge]=np.array((1.0,.86,.25))*.88
        h=min(64,1004-y0)
        color[y0:y0+h,x0:x0+64,:3]=rgb[:h]
        normal[y0:y0+h,x0:x0+64,:3]=n[:h]*.5+.5

# No leaf stamps on the canopy. A continuous small-scale foliage field avoids
# recognizable images crossing UV seams or stretching over bevels.
fy,fx=np.mgrid[0:625,0:1024]
field=(np.sin(fx*.055+np.sin(fy*.039)*2)+np.sin(fy*.067+fx*.027)+.5*np.sin(fx*.13-fy*.11))/2.5
warm=np.clip(field*.5+.5,0,1)
color[379:1004,:,:3]=np.array((.88,.12,.018))[None,None,:]*(1-warm[:,:,None])+np.array((1.0,.48,.025))[None,None,:]*warm[:,:,None]
dy,dx=np.gradient(field*.0015)
foliage_n=np.stack((-dx*24,-dy*24,np.ones_like(dx)),axis=2)
foliage_n/=np.linalg.norm(foliage_n,axis=2,keepdims=True)
normal[379:1004,:,:3]=foliage_n*.5+.5

palette={}
for i,(name,rgb) in enumerate([('leaf_red',(1.0,.10,.015)),('leaf_gold',(1.0,.72,.025)),('stem',(.80,.65,.41)),('cap',(.66,.24,.075)),('nut',(.50,.25,.075)),('acorn_cap',(.30,.15,.055))]):
    x0=i*160+16;y0=350
    color[y0:y0+26,x0:x0+144,:3]=rgb;normal[y0:y0+26,x0:x0+144,:3]=(.5,.5,1)
    palette[name]=((x0+72)/1024,(y0+13)/1024)

material=bpy.data.materials.new('FallKit | Shared opaque Albedo + Normal');material.use_nodes=True
nodes=material.node_tree.nodes;shader=nodes.get('Principled BSDF');shader.inputs['Roughness'].default_value=.86
maps=[]
for image_name,array in [('FallKit_Albedo_1024',color),('FallKit_Normal_1024',normal)]:
    image=bpy.data.images.new(image_name,1024,1024,alpha=False)
    if 'Normal' in image_name:image.colorspace_settings.name='Non-Color'
    array[:,:,3]=1;image.pixels.foreach_set(array.reshape(-1));image.update();image.filepath_raw=str(OUT/(image_name+'.png'));image.file_format='PNG';image.save();image.pack();maps.append(image)
cnode=nodes.new('ShaderNodeTexImage');cnode.name='Shared Albedo Atlas';cnode.image=maps[0]
nnode=nodes.new('ShaderNodeTexImage');nnode.name='Shared Tangent Normal Atlas';nnode.image=maps[1]
nmap=nodes.new('ShaderNodeNormalMap');nmap.inputs['Strength'].default_value=.65
material.node_tree.links.new(cnode.outputs['Color'],shader.inputs['Base Color']);material.node_tree.links.new(nnode.outputs['Color'],nmap.inputs['Color']);material.node_tree.links.new(nmap.outputs['Normal'],shader.inputs['Normal'])

class Builder:
    def __init__(self):self.v=[];self.f=[];self.uv=[]
    def face(self,points,name):
        ids=list(range(len(self.v),len(self.v)+len(points)));self.v.extend(tuple(p) for p in points);self.f.append(ids)
        u,v=palette[name];self.uv.append([(u+.007*math.cos(math.tau*j/len(points)),v+.006*math.sin(math.tau*j/len(points))) for j in range(len(points))])
    def cylinder(self,center,radius,height,name,sides=4):
        c=Vector(center);rings=[[c+Vector((math.cos(math.tau*j/sides)*radius,math.sin(math.tau*j/sides)*radius,z)) for j in range(sides)] for z in [0,height]]
        for j in range(sides):self.face([rings[0][j],rings[0][(j+1)%sides],rings[1][(j+1)%sides],rings[1][j]],name)
        self.face(list(reversed(rings[0])),name);self.face(rings[1],name)
    def mesh(self):
        mesh=bpy.data.meshes.new('Fall_MushroomAcornLeaves_Shared');mesh.from_pydata(self.v,[],self.f);mesh.update();uv=mesh.uv_layers.new(name='FallKitAtlasUV')
        for p,coords in zip(mesh.polygons,self.uv):
            for li,xy in zip(p.loop_indices,coords):uv.data[li].uv=xy
        mesh.materials.append(material);return mesh
b=Builder()
# A small angular mushroom, two fallen maple leaves and one faceted acorn.
c=Vector((-.86,.29,.07));b.cylinder(c,.055,.24,'stem')
top=c+Vector((0,0,.34));cap=[c+Vector((math.cos(j*math.tau/6)*.22,math.sin(j*math.tau/6)*.22,.23)) for j in range(6)]
for j in range(6):b.face([top,cap[j],cap[(j+1)%6]],'cap')
b.face(list(reversed(cap)),'stem')
for i,(px,py,angle) in enumerate([(.15,-.35,.35),(.63,-.06,-.6),(-.40,-.29,1.3),(-.06,.33,-1.1),(.83,-.42,.75)]):
    center=Vector((px,py,.083));points=[]
    for u,v in polygon:
        points.append(center+Vector(((u*math.cos(angle)-v*math.sin(angle))*.22,(u*math.sin(angle)+v*math.cos(angle))*.22,0)))
    for j in range(len(points)):b.face([center+Vector((0,0,.015)),points[j],points[(j+1)%len(points)]],'leaf_red' if i==0 else 'leaf_gold')
c=Vector((.93,.34,.16));r=.105
ring=[c+Vector((math.cos(j*math.pi/2)*r,math.sin(j*math.pi/2)*r,0)) for j in range(4)]
for j in range(4):b.face([c+Vector((0,0,.12)),ring[j],ring[(j+1)%4]],'nut');b.face([c-Vector((0,0,.09)),ring[(j+1)%4],ring[j]],'nut')
b.cylinder(c+Vector((0,0,.05)),.12,.065,'acorn_cap',4)
props=b.mesh()

# Keep the original six branches, replace all beveled boxes with asymmetric,
# flattened twelve-sided foliage fans. Separate actual maple silhouettes use
# solid palette UVs, so their lobes cannot be warped by texture projection.
source_tree=next(o for o in exports if o.name.startswith('Sakura_'))
bark_index=source_tree.vertex_groups['BakeBarkVertices'].index
bark_ids={v.index for v in source_tree.data.vertices if any(g.group==bark_index and g.weight>.5 for g in v.groups)}
tv=[];tf=[];tu=[]
for p in source_tree.data.polygons:
    if not all(i in bark_ids for i in p.vertices):continue
    start=len(tv);tv.extend(tuple(source_tree.data.vertices[i].co) for i in p.vertices)
    tf.append(tuple(range(start,len(tv))))
    tu.append([tuple(source_tree.data.uv_layers.active.data[i].uv) for i in p.loop_indices])
canopy_start=len(tf)
lobes=[((.61,-.57,1.91),(.62,.50,.34)),((1.05,-.37,2.40),(.64,.52,.35)),
       ((1.59,.10,2.64),(.66,.51,.36)),((2,.55,2.17),(.59,.55,.33)),
       ((2.29,-.25,2.66),(.63,.52,.34)),((1.63,-.61,2.16),(.64,.52,.35)),
       ((2.10,.10,2.92),(.54,.47,.29))]
def tree_face(ids,leaf=None):
    tf.append(tuple(ids))
    if leaf:
        uv=palette[leaf];tu.append([uv]*len(ids));return
    points=[Vector(tv[i]) for i in ids]
    n=(points[1]-points[0]).cross(points[2]-points[0]);axis=max(range(3),key=lambda i:abs(n[i]))
    a,c=[i for i in range(3) if i!=axis]
    # Equal pixel scale on both axes, independent of each face's dimensions.
    tu.append([(.25+p[a]*.11,.58+p[c]*.11) for p in points])
for k,(center,scale) in enumerate(lobes):
    center=Vector(center);sx,sy,sz=scale;sz*=1.25;start=len(tv);segments=12
    for ring in range(2):
        for j in range(segments):
            angle=math.tau*j/segments+k*.29
            r=(1+.06*math.sin(angle*3+k*1.7))*(.87 if ring==0 else .96)
            tv.append(tuple(center+Vector((math.cos(angle)*sx*r,math.sin(angle)*sy*r,(.32 if ring else -.45)*sz+.06*sz*math.sin(angle*2+k)))))
    tv.extend([tuple(center+Vector((-.07*sx,.03*sy,sz*.85))),tuple(center+Vector((.06*sx,-.02*sy,-sz*1.1)))])
    for j in range(segments):
        a=start+j;b0=start+(j+1)%segments;c=start+segments+(j+1)%segments;d=start+segments+j
        tree_face([a,b0,c]);tree_face([a,c,d]);tree_face([d,c,start+segments*2]);tree_face([b0,a,start+segments*2+1])
canopy_end=len(tf)
leaf_specs=[(p,(0,.84,.55)) for p in [(.40,.02,1.98),(1.0,.20,2.55),(1.64,.64,2.88),(2.43,.30,2.73),(1.67,-.04,2.25),(2.2,.65,3.02)]]
for center,scale in lobes[:6]:
    cx,cy,cz=center;sx,sy,sz=scale
    leaf_specs.append(((cx-.05,cy-sy*.96-.025,cz+.03),(0,-.92,.39)))
    leaf_specs.append(((cx+.12,cy+sy*.40,cz+sz*1.25*.68+.025),(.10,.65,.76)))
for i,(position,leaf_normal) in enumerate(leaf_specs):
    center=Vector(position);start=len(tv);angle=i*.63-.8
    leaf_normal=Vector(leaf_normal).normalized()
    origin=center+leaf_normal*3;hits=[]
    for face in tf[canopy_start:canopy_end]:
        a,b0,c=(Vector(tv[j]) for j in face)
        hit=intersect_ray_tri(a,b0,c,-leaf_normal,origin,True)
        if hit is not None and (hit-origin).dot(-leaf_normal)>0:
            n=(b0-a).cross(c-a).normalized()
            if n.dot(leaf_normal)<0:n=-n
            hits.append(((hit-origin).length,hit,n))
    if hits:
        _,surface,n=min(hits,key=lambda h:h[0]);leaf_normal=(n*.8+leaf_normal*.2).normalized();center=surface+leaf_normal*.022
    leaf_u=Vector((1,0,0));leaf_u=(leaf_u-leaf_normal*leaf_u.dot(leaf_normal)).normalized();leaf_v=leaf_normal.cross(leaf_u)
    size=.26*(.97+.06*math.sin(i*1.7))
    for u,v in polygon:
        x=(u*math.cos(angle)-v*math.sin(angle))*size;y=(u*math.sin(angle)+v*math.cos(angle))*size
        tv.append(tuple(center+leaf_u*x+leaf_v*y))
    tv.append(tuple(center+leaf_normal*.016))
    for j in range(len(polygon)):tree_face([start+len(polygon),start+j,start+(j+1)%len(polygon)],'leaf_gold' if i%3 else 'leaf_red')
tree_mesh=bpy.data.meshes.new('Fall_Maple_OrganicFans_Shared');tree_mesh.from_pydata(tv,[],tf);tree_mesh.update()
tree_uv=tree_mesh.uv_layers.new(name='FallKitAtlasUV')
for p,coords in zip(tree_mesh.polygons,tu):
    p.use_smooth=canopy_start<=p.index<canopy_end
    for li,uv in zip(p.loop_indices,coords):tree_uv.data[li].uv=uv
tree_mesh.materials.append(material)
import sys
sys.path.insert(0,str(OUT))
from bake_maple_atlas import bake
atlas_audit=bake(tree_mesh,canopy_start,canopy_end,color,normal,polygon,maps,OUT)
from bake_layered_maple import bake_layered
atlas_audit.update(bake_layered(tree_mesh,canopy_start,canopy_end,polygon,material,maps,OUT))
(OUT/'MapleUV_Report.json').write_text(json.dumps(atlas_audit,indent=2),encoding='utf-8')

seen=set()
for o in exports:
    if o.name.startswith('Sakura_'):o.data=tree_mesh;o.name=o.name.replace('Sakura_','Maple_')
    if o.name.startswith('Flowers_'):o.data=props;o.name=o.name.replace('Flowers_','AutumnProps_')
    if o.data.as_pointer() not in seen:seen.add(o.data.as_pointer());o.data.materials.clear();o.data.materials.append(material)
    for slot in o.material_slots:slot.link='DATA';slot.material=material
    for p in o.data.polygons:p.material_index=0
    o['season']='Fall';o['future_fbx']=o.name+'.fbx'
root=body.parent;root.name='FallTower_ASSEMBLY | Select to move all'
root['style']='Asymmetric softened maple canopies, geometric maple leaves, russet ledges; bare top.'
# Keep the Blender assembly clear too; 50m variants receive their own placement
# pass in RefineFallStages.cs because their ledge heights differ from this source.
bpy.context.view_layer.update()
def bounds(o):
    p=np.array([tuple(o.matrix_world@Vector(c)) for c in o.bound_box]);return p.min(axis=0),p.max(axis=0)
plates=[bounds(o) for o in exports if o.name.startswith('Platform_')]
def overlap(a,b,pad=0):return np.all(a[1]+pad>b[0]) and np.all(a[0]-pad<b[1])
for tree in [o for o in exports if o.name.startswith('Maple_')]:
    lo,hi=bounds(tree)
    if '_Ledge_' in tree.name:
        support=min(plates,key=lambda p:np.linalg.norm((p[0]+p[1]-lo-hi)*.5))
        delta=support[1][2]+.10-lo[2]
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
    if coll.name.startswith('03 |'):coll.name='03 | Individual maple trees'
    if coll.name.startswith('04 |'):coll.name='04 | Fallen leaves mushroom acorn'
    if coll.name.startswith('SPRING_TOWER'):coll.name='FALL_TOWER | Mobile kit'
floor=bpy.data.objects.get('Studio ground - exclude')
if floor:
    floor.data.materials[0]=floor.data.materials[0].copy();floor.data.materials[0].node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.64,.47,.28,1)
scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.88,.78,.63,1)
bpy.context.view_layer.update();assert original_vertices==[tuple(v.co) for v in body.data.vertices]
assert all(o.material_slots[0].material==material and o.data.uv_layers.active for o in exports)
def tris(mesh):mesh.calc_loop_triangles();return len(mesh.loop_triangles)
report={'source_template_height':30,'runtime_map_height':50,'runtime_theme_height':100,'base_environment_triangles':sum(tris(o.data) for o in exports),'tree_triangles':tris(next(o for o in exports if o.name.startswith('Maple_')).data),'props_triangles':tris(props),'elements':len(exports),'shared_materials':1,'atlas_resolution':[1024,1024],'albedo_atlases':1,'normal_atlases':1,'opaque':True,'bare_top':True}
(OUT/'Fall_ModelReport.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
for text in list(bpy.data.texts):bpy.data.texts.remove(text)
text=bpy.data.texts.new('Fall | Mobile kit');text.write(json.dumps(report,indent=2)+'\n30m authoring template; runtime 50m variants are generated by Build50mMaps.cs. Props remain separate for FBX.\n')
scene.render.engine='CYCLES';scene.cycles.samples=20;scene.cycles.use_denoising=True
scene.camera=bpy.data.objects['Camera | Approval front'];scene.render.resolution_x=1000;scene.render.resolution_y=1400;scene.render.filepath=str(PREVIEW/'Fall_Kit.png')
bpy.ops.object.select_all(action='DESELECT');root.select_set(True);bpy.context.view_layer.objects.active=root
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'Fall_EarthTower_Mobile.blend'))
bpy.ops.render.render(write_still=True)
print('FALL_KIT_COMPLETE',json.dumps(report))
