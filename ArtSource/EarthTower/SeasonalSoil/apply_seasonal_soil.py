"""Update only soil atlas regions, retaining geometry, materials and atlas layout.
Run with Blender --background --factory-startup --python this_file.
"""
import bpy, json, shutil
import numpy as np
from pathlib import Path

HERE=Path(__file__).resolve().parent
ART=HERE.parent
ROOT=ART.parents[1]
config=json.loads((HERE/'SeasonalSoil_Palette.json').read_text())
reports=[]
for season,c in config.items():
    folder=ART/season/c['folder']
    bpy.ops.wm.open_mainfile(filepath=str(folder/c['blend']))
    scene=bpy.context.scene
    meshes=[o for o in scene.objects if o.type=='MESH' and o.get('export_unit')]
    before={o.name:[tuple(v.co) for v in o.data.vertices] for o in meshes}
    image=bpy.data.images[c['atlas']]
    pixels=np.array(image.pixels[:],dtype=np.float32).reshape(1024,1024,4)
    original=pixels.copy()
    mask=np.zeros((1024,1024),dtype=bool)
    if 'accent_index' in c:
        mask[:256,:256]=True
        pixels[:256,:256,:3]=c['soil']
        i=c['accent_index'];x=(i%4)*256;y=(i//4)*256
        mask[y:y+256,x:x+256]=True
        pixels[y:y+256,x:x+256,:3]=c['accent']
    else:
        body=bpy.data.objects['EarthBody_8x8x30']
        tiles={(int(v.uv.x*1024)//128,int(v.uv.y*1024)//40) for v in body.data.uv_layers.active.data}
        for tx,ty in tiles:
            if ty>=4:continue
            tile=pixels[ty*40:(ty+1)*40,tx*128:(tx+1)*128,:3]
            # Preserve the subtle baked variation of the original winter soil.
            shade=np.clip(tile.mean(axis=2)/max(float(tile.mean()),1e-8),.80,1.15)
            tile[:]=np.array(c['soil'])*shade[:,:,None]
            mask[ty*40:(ty+1)*40,tx*128:(tx+1)*128]=True
    assert np.array_equal(original[~mask],pixels[~mask])
    image.pixels.foreach_set(pixels.reshape(-1));image.update()
    image.filepath_raw=str(folder/(c['atlas']+'.png'));image.file_format='PNG';image.save()
    if image.packed_file:image.unpack(method='REMOVE')
    image.source='FILE';image.reload();image.pack()
    dest=ROOT/'Assets/_Project/_Graphics/EarthTower'/season/'Textures'/(c['atlas']+'.png')
    shutil.copy2(folder/(c['atlas']+'.png'),dest)
    assert all(before[o.name]==[tuple(v.co) for v in o.data.vertices] for o in meshes)
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/c['blend']))
    reports.append({'season':season,'soil':c['soil'],'modified_pixels':int(mask.sum()),'outside_region_unchanged':True,'geometry_unchanged':True,'source':str(folder/c['blend']),'unity_atlas':str(dest)})
(HERE/'Blender_AtlasValidation.json').write_text(json.dumps(reports,indent=2),encoding='utf-8')
print('SEASONAL_SOIL_UPDATED',json.dumps(reports))
