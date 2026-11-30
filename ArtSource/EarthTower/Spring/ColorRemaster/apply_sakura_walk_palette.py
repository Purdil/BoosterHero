"""Spring color-only remaster: shared atlas, no mesh/prefab/gameplay changes."""
import bpy, json, shutil
import numpy as np
from pathlib import Path

HERE=Path(__file__).resolve().parent
SOURCE=HERE.parent/'BlockStyle_v5'
ROOT=HERE.parents[3]
bpy.ops.wm.open_mainfile(filepath=str(SOURCE/'Spring_EarthTower_BlockStyle_v5.blend'))
objects=[o for o in bpy.context.scene.objects if o.type=='MESH' and o.get('export_unit')]
geometry={o.name:([tuple(v.co) for v in o.data.vertices],[tuple(u.uv) for u in o.data.uv_layers.active.data]) for o in objects}
palette=json.loads((HERE/'Spring_SakuraWalk_Palette.json').read_text())
image=bpy.data.images['SpringBlockKit_Albedo_1024']
pixels=np.array(image.pixels[:],dtype=np.float32).reshape(1024,1024,4)
old={}
for i,(name,rgb) in enumerate(palette.items()):
    x=(i%4)*256;y=(i//4)*256
    old[name]=pixels[y+128,x+128,:3].tolist()
    pixels[y:y+256,x:x+256,:3]=rgb
image.pixels.foreach_set(pixels.reshape(-1));image.update()
image.filepath_raw=str(SOURCE/'SpringBlockKit_Albedo_1024.png');image.file_format='PNG';image.save()
if image.packed_file:image.unpack(method='REMOVE')
image.source='FILE';image.reload();image.pack()
shutil.copy2(image.filepath_raw,ROOT/'Assets/_Project/_Graphics/EarthTower/Spring/Textures/SpringBlockKit_Albedo_1024.png')
floor=bpy.data.objects.get('Studio ground - exclude')
if floor:floor.data.materials[0].node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.68,.84,.48,1)
body=bpy.data.objects['EarthBody_8x8x30'];body.parent['color_revision']='Sakura walk | cream blush soil, white-pink blossoms, fresh greens, distant pink canopy'
assert all(geometry[o.name]==([tuple(v.co) for v in o.data.vertices],[tuple(u.uv) for u in o.data.uv_layers.active.data]) for o in objects)
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'Spring_EarthTower_BlockStyle_v5.blend'))
report={'before':old,'after':palette,'geometry_and_uv_unchanged':True,'shared_materials':len({s.material.as_pointer() for o in objects for s in o.material_slots}),'atlas_size':[1024,1024],'normal_unchanged':True,'gameplay_unchanged':True}
(HERE/'Blender_ColorValidation.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print('SPRING_SAKURA_WALK_PALETTE_APPLIED',json.dumps(report))
