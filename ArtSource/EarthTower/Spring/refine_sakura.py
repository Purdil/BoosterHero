"""Refine only sakura meshes in the existing Blender approval assembly.
Preserves tower/platform meshes, every placement, parent and export origin.
Creates a versioned .blend and actual Blender approval renders; no FBX export.
"""
import bpy
import math
import random
import json
from pathlib import Path
from mathutils import Vector

OUT=Path(__file__).resolve().parent
SOURCE=OUT/'Spring_EarthTower_Approval.blend'
DEST=OUT/'Spring_EarthTower_SakuraDetail_v2.blend'
PREVIEW=OUT/'Previews'
bpy.ops.wm.open_mainfile(filepath=str(SOURCE))
scene=bpy.context.scene
random.seed(271028)

def material(name,color):
    m=bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes=True
    m.diffuse_color=(*color,1)
    p=m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=(*color,1)
    p.inputs['Roughness'].default_value=.83
    return m

mats=[material('Sakura v2 | Bark warm',(.22,.091,.036)),
      material('Sakura v2 | Bark lit',(.30,.145,.064)),
      material('Sakura v2 | Inner blush',(.65,.16,.30)),
      material('Sakura v2 | Petal rose',(.94,.32,.49)),
      material('Sakura v2 | Petal blush',(1,.49,.64)),
      material('Sakura v2 | Petal pale',(1,.68,.77)),
      material('Sakura v2 | Petal ivory',(1,.80,.84)),
      material('Sakura v2 | Flower heart',(.62,.12,.24)),
      material('Sakura v2 | Stamen honey',(.95,.52,.16)),
      material('Sakura v2 | Leaf buds',(.18,.36,.065))]

class Builder:
    def __init__(self):
        self.v=[];self.f=[];self.mi=[]
    def face(self,indices,mi):
        self.f.append(tuple(indices));self.mi.append(mi)
    def branch(self,a,b,r1,r2):
        a,b=Vector(a),Vector(b)
        axis=(b-a).normalized()
        x=axis.cross(Vector((0,1,0))).normalized()
        if x.length<.1:x=axis.cross(Vector((1,0,0))).normalized()
        y=axis.cross(x).normalized()
        start=len(self.v)
        for point,r in [(a,r1),(a.lerp(b,.45),r1*.55+r2*.45),(b,r2)]:
            for i in range(7):
                angle=math.tau*i/7
                self.v.append(tuple(point+r*(math.cos(angle)*x+math.sin(angle)*y)))
        self.face([start+i for i in reversed(range(7))],0)
        for row in range(2):
            for i in range(7):
                self.face([start+row*7+i,start+row*7+(i+1)%7,start+(row+1)*7+(i+1)%7,start+(row+1)*7+i],1 if i in (1,2) else 0)
        self.face([start+14+i for i in range(7)],0)
    def ellipsoid(self,center,scale,mi):
        c=Vector(center);start=len(self.v)
        # Small faceted buds and hidden inner blossom support, never large balls.
        self.v.append(tuple(c+Vector((0,0,scale[2]))))
        for z,rad in [(.5,.866),(-.5,.866)]:
            for j in range(8):
                a=math.tau*j/8
                self.v.append(tuple(c+Vector((rad*math.cos(a)*scale[0],rad*math.sin(a)*scale[1],z*scale[2]))))
        self.v.append(tuple(c-Vector((0,0,scale[2]))))
        for j in range(8):
            k=(j+1)%8
            self.face((start,start+1+j,start+1+k),mi)
            self.face((start+1+j,start+9+j,start+9+k,start+1+k),mi)
            self.face((start+17,start+9+k,start+9+j),mi)
    def bloom(self,center,normal,radius,phase,palette):
        c=Vector(center);normal=Vector(normal).normalized()
        tangent=normal.cross(Vector((0,0,1)))
        if tangent.length<.1:tangent=normal.cross(Vector((0,1,0)))
        tangent.normalize();bitangent=normal.cross(tangent).normalized()
        # Five distinct notched petals with a shallow bowl and actual thickness.
        outline=[(0,0),(-.28,.18),(-.48,.52),(-.45,.86),(-.23,1.0),(0,.86),(.23,1.0),(.45,.86),(.48,.52),(.28,.18)]
        for petal in range(5):
            a=phase+math.tau*petal/5
            outward=math.cos(a)*tangent+math.sin(a)*bitangent
            side=-math.sin(a)*tangent+math.cos(a)*bitangent
            length=radius*random.uniform(.94,1.07)
            start=len(self.v)
            for lower in [False,True]:
                for u,v in outline:
                    cup=(.02+.13*v*v)*radius-(.045*radius if lower else 0)
                    point=c+outward*(v*length+radius*.06)+side*(u*radius*.89)+normal*cup
                    self.v.append(tuple(point))
            fan=len(self.v)
            self.v.append(tuple(c+outward*length*.51+normal*radius*.12))
            for j in range(10):
                self.face((fan,start+j,start+(j+1)%10),palette if j%4 else min(palette+1,6))
                self.face((start+j,start+10+j,start+10+(j+1)%10,start+(j+1)%10),max(3,palette-1))
            self.face([start+10+j for j in reversed(range(10))],max(3,palette-1))
        self.ellipsoid(c+normal*radius*.04,(radius*.115,)*3,7)
        for k in range(5):
            a=phase+math.tau*k/5
            p=c+normal*radius*.14+(math.cos(a)*tangent+math.sin(a)*bitangent)*radius*.16
            self.ellipsoid(p,(radius*.033,)*3,8)

def make_tree(name,seed):
    random.seed(seed)
    b=Builder()
    forks=[((0,0,0),(.68,0,.5),.23,.185),
           ((.68,0,.5),(1.30,.03,1.26),.185,.125),
           ((1.30,.03,1.26),(1.57,.0,2.05),.125,.060),
           ((.82,0,.68),(.57,-.55,1.52),.12,.045),
           ((1.2,.02,1.12),(1.95,.52,1.78),.105,.038),
           ((1.50,0,1.82),(2.10,-.30,2.39),.075,.028)]
    for a,c,r1,r2 in forks:b.branch(a,c,r1,r2)
    lobes=[(.61,-.57,1.91),(1.05,-.37,2.40),(1.59,.10,2.64),
           (2.00,.55,2.17),(2.29,-.25,2.66),(1.63,-.61,2.16),
           (2.10,.10,2.92)]
    flowers=0
    for li,lobe in enumerate(lobes):
        c=Vector(lobe)
        r=random.uniform(.40,.50)
        anchor=c-Vector((.13,.02,.42))
        b.branch(anchor,c,.035,.013)
        # Small interior masses provide depth; the silhouette is made of flowers.
        b.ellipsoid(c,(r*.68,r*.67,r*.61),2 if li%3==0 else 3)
        count=19 if li<6 else 13
        for j in range(count):
            z=1-2*(j+.5)/count
            angle=j*2.399963229728653+li*.61
            direction=Vector((math.sqrt(1-z*z)*math.cos(angle),math.sqrt(1-z*z)*math.sin(angle),z))
            point=c+Vector((direction.x*r,direction.y*r*.92,direction.z*r*.84))
            if j%5==0:b.branch(anchor,point,.018,.007)
            b.bloom(point,direction,random.uniform(.16,.245),random.uniform(0,math.tau),[4,5,5,6,4,3][(j+li)%6])
            flowers+=1
        # Outer bud sprays break the old spherical canopy silhouette.
        for j in range(3):
            angle=random.uniform(0,math.tau)
            p=c+Vector((math.cos(angle)*r*1.15,math.sin(angle)*r*.95,random.uniform(-.15,.40)))
            b.branch(c,p,.018,.006)
            b.ellipsoid(p,(.066,.060,.092),3 if j%2 else 4)
    # Visible flowering twigs below the crown emphasize tree structure.
    for a,c in [((.82,-.05,.78),(.76,-.38,1.18)),((1.34,.08,1.40),(1.74,.30,1.54))]:
        b.branch(a,c,.035,.008)
        b.bloom(c,(.2,-.85,.5),.15,.3,5)
        flowers+=1
    mesh=bpy.data.meshes.new(name+' | Layered five-petal sakura')
    mesh.from_pydata(b.v,[],b.f)
    mesh.update()
    for m in mats:mesh.materials.append(m)
    for p,i in zip(mesh.polygons,b.mi):p.material_index=i
    return mesh,flowers

untouched={o.name:{'vertices':len(o.data.vertices),'matrix':list(sum((list(row) for row in o.matrix_world),[]))}
           for o in bpy.data.objects if o.type=='MESH' and not o.name.startswith('Sakura_')}
trees=[o for o in bpy.data.objects if o.type=='MESH' and o.name.startswith('Sakura_')]
report=[]
for i,o in enumerate(sorted(trees,key=lambda o:o.name)):
    old=o.data
    o.data,flowers=make_tree(o.name,27027+i*71)
    if old.users==0:bpy.data.meshes.remove(old)
    o['detail_revision']='v2 | layered notched five-petal blossoms, buds and branching twigs'
    o['blossom_count']=flowers
    report.append({'name':o.name,'flowers':flowers,'vertices':len(o.data.vertices),'polygons':len(o.data.polygons)})

for name,expected in untouched.items():
    o=bpy.data.objects[name]
    assert len(o.data.vertices)==expected['vertices']
    assert list(sum((list(row) for row in o.matrix_world),[]))==expected['matrix']

scene.camera=bpy.data.objects['Camera | Approval front']
scene.render.resolution_x=1200
scene.render.resolution_y=1600
scene.cycles.samples=24
scene.render.filepath=str(PREVIEW/'Spring_SakuraDetail_v2.png')
# Make a second camera that shows an actual major canopy rather than distant ledges.
camdata=bpy.data.cameras.new('Camera | Sakura flower closeup v2')
camdata.type='ORTHO';camdata.ortho_scale=5.7
cam=bpy.data.objects.new('Camera | Sakura flower closeup v2',camdata)
bpy.data.collections['90 | Studio - EXCLUDE FROM FBX'].objects.link(cam)
target=Vector((-5.2,-5.9,25.1))
cam.location=target+Vector((4,-9,4))
cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
note=bpy.data.texts.new('Sakura v2 | Revision notes')
note.write('Only the ten sakura meshes are replaced. Original placements and export roots are preserved.\nEach canopy has 129 explicit five-petal blossoms, notched petal tips, layered colors, tiny stamens, closed buds, and additional fine forked twigs.\nTower, bare top, platforms, grass, flowers and character reference are unchanged.\nNo FBX export or Unity changes.\n')
scene.render.image_settings.file_format='PNG'
bpy.ops.wm.save_as_mainfile(filepath=str(DEST))
(OUT/'SakuraDetail_v2_Report.json').write_text(json.dumps({'trees':report,'unchanged_meshes':len(untouched),'body_platforms_preserved':True,'fbx_exported':False},indent=2),encoding='utf-8')
bpy.ops.render.render(write_still=True)
scene.camera=cam
scene.render.resolution_x=1400
scene.render.resolution_y=1200
scene.cycles.samples=32
scene.render.filepath=str(PREVIEW/'Spring_SakuraCloseup_v2.png')
bpy.ops.render.render(write_still=True)
print('SAKURA_DETAIL_V2_COMPLETE',json.dumps(report))
