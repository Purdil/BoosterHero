"""Spring-style selected-to-active albedo/normal bake from layered real leaves."""
import bpy
import math
import random
import numpy as np
from mathutils import Vector

def bake_layered(mesh,begin,end,outline,material,images,out):
    original=bpy.context.window.scene
    scene=bpy.data.scenes.new('Temporary layered maple bake')
    scene.render.engine='CYCLES';scene.cycles.samples=8
    bpy.context.window.scene=scene
    palette=[(.70,.045,.006,1),(.92,.16,.008,1),(1,.35,.014,1),(.92,.55,.025,1),(.47,.018,.004,1)]
    materials=[]
    for i,rgb in enumerate(palette):
        m=bpy.data.materials.new('Bake maple leaf '+str(i));m.use_nodes=True
        m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=rgb
        m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value=.85;materials.append(m)
    vertices=[];faces=[];indices=[];custom_normals=[]
    def face(points,mi,normals=None):
        start=len(vertices);vertices.extend(tuple(p) for p in points);faces.append(tuple(range(start,len(vertices))));indices.append(mi)
        custom_normals.append(normals)
    rng=random.Random(110227)
    target_faces=list(mesh.polygons)[begin:end]
    for p in target_faces:
        face([mesh.vertices[i].co for i in p.vertices],0,[mesh.vertices[i].normal.copy() for i in p.vertices])
    leaves=0
    # Each lobe has leaves distributed over its entire surface, as with Sakura.
    # True geometry provides the overlaps, folded centres and silhouette shading.
    for i,p in enumerate(target_faces):
        if i%2:continue
        a,b,c=[mesh.vertices[j].co.copy() for j in p.vertices]
        r1=math.sqrt(rng.random());r2=rng.random();center=a*(1-r1)+b*(r1*(1-r2))+c*(r1*r2)
        normal=sum((mesh.vertices[j].normal for j in p.vertices),Vector()).normalized()
        if normal.length<.5:normal=p.normal.copy()
        tangent=normal.cross(Vector((0,0,1)))
        if tangent.length<.1:tangent=normal.cross(Vector((0,1,0)))
        tangent.normalize();bitangent=normal.cross(tangent).normalized()
        phase=rng.uniform(0,math.tau);u=tangent*math.cos(phase)+bitangent*math.sin(phase);v=normal.cross(u)
        size=rng.uniform(.23,.29);center+=normal*rng.uniform(.018,.055)
        ring=[center+u*x*size+v*y*size+normal*(.025*abs(x)+.012*y)*size for x,y in outline]
        middle=center+normal*size*.12
        colour=[0,1,1,2,2,3,4][i//2%7]
        for j in range(len(ring)):face([middle,ring[j],ring[(j+1)%len(ring)]],colour if j%5 else max(0,colour-1))
        leaves+=1
    highmesh=bpy.data.meshes.new('Bake layered maple leaves');highmesh.from_pydata(vertices,[],faces);highmesh.update()
    for m in materials:highmesh.materials.append(m)
    for p,mi in zip(highmesh.polygons,indices):p.material_index=mi
    loop_normals=[]
    for p,normals in zip(highmesh.polygons,custom_normals):
        p.use_smooth=normals is not None
        loop_normals.extend(normals if normals is not None else [p.normal.copy()]*len(p.loop_indices))
    highmesh.normals_split_custom_set(loop_normals)
    high=bpy.data.objects.new('Detailed maple source',highmesh);scene.collection.objects.link(high)
    low=bpy.data.objects.new('Mobile maple target',mesh);scene.collection.objects.link(low)
    settings=scene.render.bake;settings.use_selected_to_active=True;settings.cage_extrusion=.18;settings.max_ray_distance=.6
    settings.margin=3;settings.use_clear=False;settings.use_pass_direct=False;settings.use_pass_indirect=False;settings.use_pass_color=True;settings.normal_space='TANGENT'
    saved=[np.array(im.pixels[:],dtype=np.float32).reshape(1024,1024,4) for im in images]
    try:
        bpy.ops.object.select_all(action='DESELECT');high.select_set(True);low.select_set(True);bpy.context.view_layer.objects.active=low
        for image,kind,node in zip(images,['DIFFUSE','NORMAL'],['Shared Albedo Atlas','Shared Tangent Normal Atlas']):
            material.node_tree.nodes.active=material.node_tree.nodes[node];bpy.ops.object.bake(type=kind)
        for image,before in zip(images,saved):
            pixels=np.array(image.pixels[:],dtype=np.float32).reshape(1024,1024,4)
            pixels[:379]=before[:379];pixels[832:]=before[832:]
            image.pixels.foreach_set(pixels.reshape(-1));image.update();image.filepath_raw=str(out/(image.name+'.png'));image.save();image.pack()
    finally:
        bpy.context.window.scene=original
        bpy.data.objects.remove(high,do_unlink=True);bpy.data.objects.remove(low,do_unlink=True)
        bpy.data.scenes.remove(scene);bpy.data.meshes.remove(highmesh)
        for m in materials:bpy.data.materials.remove(m)
    return {'method':'Spring-style layered geometry albedo and tangent normal bake','baked_source_leaves':leaves,'runtime_extra_triangles_from_bake':0}
