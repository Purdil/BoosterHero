"""Isometric triangle UV packing and object-space foliage bake for the shared atlas."""
import math
import numpy as np

def bake(mesh, begin, end, color, normal, polygon, images, out):
    faces=[]
    for face in list(mesh.polygons)[begin:end]:
        p=np.array([mesh.vertices[i].co[:] for i in face.vertices],float)
        e=p[1]-p[0];e/=np.linalg.norm(e)
        n=np.cross(e,p[2]-p[0]);n/=np.linalg.norm(n);v=np.cross(n,e)
        xy=np.stack(((p-p[0])@e,(p-p[0])@v),axis=1)
        lo=xy.min(axis=0);xy-=lo
        faces.append(dict(face=face,p=p,xy=xy,e=e,v=v,lo=lo,size=xy.max(axis=0)))
    # One global texel density; no per-axis rescaling or stretched bevel islands.
    for density in range(100,29,-1):
        x=0;y=379;row=0;packed=[]
        for item in sorted(faces,key=lambda f:-f['size'][1]):
            w,h=np.ceil(item['size']*density).astype(int)+8
            if x+w>1024:x=0;y+=row;row=0
            packed.append((item,x,y,w,h));x+=w;row=max(row,h)
        if y+row<=832:break
    else:raise RuntimeError('Canopy UV islands do not fit')
    def field(p):
        # The large geometric leaves carry the readable silhouettes. Keep the
        # underlying foliage quiet, without competing tiny stamped leaves.
        mottling=.5+.25*np.sin(p[...,0]*5.1+p[...,2]*3.4)+.25*np.sin(p[...,1]*6.2-p[...,2]*4.7)
        rgb=np.array((.84,.13,.014))*(1-mottling[...,None])+np.array((.98,.29,.022))*mottling[...,None]
        return rgb,np.zeros(p.shape[:-1])
    for item,x,y,w,h in packed:
        yy,xx=np.mgrid[0:h,0:w];local=np.stack(((xx-4)/density,(yy-4)/density),axis=-1)+item['lo']
        p=item['p'][0]+local[...,0,None]*item['e']+local[...,1,None]*item['v']
        rgb,height=field(p);eps=1/density
        _,he=field(p+item['e']*eps);_,hv=field(p+item['v']*eps)
        n=np.stack((-(he-height)/eps,-(hv-height)/eps,np.ones_like(height)),axis=-1);n/=np.linalg.norm(n,axis=-1,keepdims=True)
        color[y:y+h,x:x+w,:3]=rgb;normal[y:y+h,x:x+w,:3]=n*.5+.5
        uv=(item['xy']*density+np.array((x+4,y+4)))/1024
        for li,coord in zip(item['face'].loop_indices,uv):mesh.uv_layers.active.data[li].uv=coord
    # Dedicated full-size leaf UVs carry stem, branching veins and serration tones.
    for tile in range(2):
        x0=tile*168;y0=840;s=160
        yy,xx=np.mgrid[0:s,0:s];u=(xx/(s-1)*1.8-.9);v=(yy/(s-1)*1.9-.8)
        veins=np.exp(-(u/.018)**2)
        for slope,offset in [(1.0,-.12),(.5,.13),(.22,.37)]:
            veins=np.maximum(veins,np.exp(-((v-offset-slope*np.abs(u))/.018)**2))
        shade=.78+.16*(1-np.abs(u)/1.1)+.12*veins+.025*np.sin(u*90+v*25)
        base=np.array((1.0,.66,.022) if tile else (1.0,.12,.012))
        color[y0:y0+s,x0:x0+s,:3]=np.clip(base*shade[...,None],0,1)
        dy,dx=np.gradient(veins*.003);nn=np.stack((-dx*40,-dy*40,np.ones_like(dx)),axis=-1);nn/=np.linalg.norm(nn,axis=-1,keepdims=True)
        normal[y0:y0+s,x0:x0+s,:3]=nn*.5+.5
    for i,face in enumerate(list(mesh.polygons)[end:]):
        leaf=(i//len(polygon));tile=1 if leaf%3 else 0
        j=i%len(polygon)
        coords=[(0,0),polygon[j],polygon[(j+1)%len(polygon)]]
        for li,(u,v) in zip(face.loop_indices,coords):
            mesh.uv_layers.active.data[li].uv=((tile*168+((u+.9)/1.8)*159)/1024,(840+((v+.8)/1.9)*159)/1024)
    for image,array in zip(images,[color,normal]):
        image.pixels.foreach_set(array.reshape(-1));image.update();image.filepath_raw=str(out/(image.name+'.png'));image.save();image.pack()
    return {'canopy_pixels_per_unit':density,'uv_edge_ratio':1.0,'canopy_islands':len(faces),'leaf_tile_pixels':160,'island_padding':4}

