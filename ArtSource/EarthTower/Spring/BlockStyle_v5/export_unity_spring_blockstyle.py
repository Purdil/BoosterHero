"""Export approved block-style v5, preserving independent prop pivots and atlases."""
import bpy,json,shutil
from pathlib import Path
HERE=Path(__file__).resolve().parent;ROOT=HERE.parents[3]
DEST=ROOT/'Assets/_Project/_Graphics/EarthTower/Spring';MODELS=DEST/'Models';TEXTURES=DEST/'Textures'
MODELS.mkdir(parents=True,exist_ok=True);TEXTURES.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(HERE/'Spring_EarthTower_BlockStyle_v5.blend'))
bpy.context.view_layer.update()
objects=sorted([o for o in bpy.context.scene.objects if o.type=='MESH' and (o.get('export_unit') or o.get('background_asset'))],key=lambda o:o.name)
shared=bpy.data.materials['SpringBlockKit | Shared opaque Albedo + Normal']
settings=dict(use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',use_space_transform=True,bake_space_transform=True,bake_anim=False,add_leaf_bones=False,use_mesh_modifiers=True,path_mode='STRIP')
unique={};instances=[]
for o in objects:
    for slot in o.material_slots:slot.link='DATA';slot.material=shared
    for p in o.data.polygons:p.material_index=0
    key=o.data.as_pointer()
    if key not in unique:
        if o.name.startswith('EarthBody'):name='SpringBlock_EarthBody'
        elif o.name.startswith('Platform_'):name='SpringBlock_Platform_'+o['platform_variant']
        elif o.name.startswith('Sakura_'):name='SpringBlock_SakuraTree_'+o['tree_variant']
        elif o.name.startswith('Flowers_'):name='SpringBlock_SakuraProps_'+o['prop_variant']
        elif o.name.startswith('GrassStones_'):name='SpringBlock_FallenPetals'
        elif o.name.startswith('SoilStrata_'):name='SpringBlock_SoilStrata'
        else:name='SpringBlock_'+o.name
        unique[key]=name
        duplicate=bpy.data.objects.new(name,o.data.copy());bpy.context.scene.collection.objects.link(duplicate)
        duplicate.data.materials.clear();duplicate.data.materials.append(shared)
        bpy.ops.object.select_all(action='DESELECT');duplicate.select_set(True);bpy.context.view_layer.objects.active=duplicate
        bpy.ops.export_scene.fbx(filepath=str(MODELS/(name+'.fbx')),**settings)
        bpy.data.objects.remove(duplicate,do_unlink=True)
    instances.append({'name':o.name,'prop':unique[key],'category':'background' if o.get('background_asset') else 'map','tree_variant':o.get('tree_variant')})
duplicates=[]
for o in objects:
    name=o.name;o.name='SOURCE_'+name
    duplicate=bpy.data.objects.new(name,o.data.copy());bpy.context.scene.collection.objects.link(duplicate);duplicate.matrix_world=o.matrix_world.copy()
    duplicate.data.materials.clear();duplicate.data.materials.append(shared);duplicates.append(duplicate)
bpy.ops.object.select_all(action='DESELECT')
for o in duplicates:o.select_set(True)
bpy.context.view_layer.objects.active=duplicates[0]
bpy.ops.export_scene.fbx(filepath=str(MODELS/'SpringBlock_AssemblyReference.fbx'),**settings)
for name in ['SpringBlockKit_Albedo_1024.png','SpringBlockKit_Normal_1024.png']:shutil.copy2(HERE/name,TEXTURES/name)
manifest={'approved_source':'ArtSource/EarthTower/Spring/BlockStyle_v5/Spring_EarthTower_BlockStyle_v5.blend','style_revision':'BlockStyle v5','assembly':'Models/SpringBlock_AssemblyReference.fbx','unique_props':list(unique.values()),'instances':instances,'height':30,'width':8,'shared_materials':1,'bare_top':True,'landing_headroom':1.8,'walk_surface_height':.06}
(DEST/'SpringManifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
print('SPRING_BLOCK_FBX_EXPORTED',json.dumps({'unique_props':len(unique),'instances':len(instances),'map_elements':sum(i['category']=='map' for i in instances),'background_elements':sum(i['category']=='background' for i in instances)}))
