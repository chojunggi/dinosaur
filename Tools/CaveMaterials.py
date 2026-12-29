import bpy as b, numpy as np, os
from pathlib import Path
root=Path.cwd()
D=root/'Assets/HanbitR3'
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
s.render.engine='CYCLES'
s.cycles.samples=96
s.world=b.data.worlds.new('Forest')
s.world.use_nodes=True
w=s.world.node_tree
env=w.nodes.new('ShaderNodeTexEnvironment')
env.image=b.data.images.load(str(D/'Forest.hdr'))
w.links.new(env.outputs[0],w.nodes['Background'].inputs[0])
b.ops.mesh.primitive_plane_add(size=12)
for i,name in enumerate(['Bone','Blade','Rock','Theropod']):
    path=(D if i<2 else D/'FossilPath')/(name+'.png')
    al=b.data.images.load(str(path))
    W,H=al.size
    buf=np.empty(W*H*4,np.float32)
    al.pixels.foreach_get(buf)
    z=buf.reshape(H,W,4)[:,:,:3].mean(2)**.45
    if i==3:z=1-z
    # Integrate horizon slopes over eight directions at five scales.
    occ=0
    for a in range(8):
        horizon=np.zeros_like(z)
        for r in (1,3,7,15,31):
            offset=tuple(np.rint([r*np.cos(a*np.pi/4),r*np.sin(a*np.pi/4)]).astype(int))
            horizon=np.maximum(horizon,(np.roll(z,offset,(0,1))-z)*5/r**.65)
        occ+=horizon/np.sqrt(1+horizon*horizon)/8
    dy,dx=np.gradient(z*3)
    n=np.stack([-dx,-dy,np.ones_like(z)],2)
    n=n/np.linalg.norm(n,axis=2,keepdims=True)*.5+.5
    def bake(label,data):
        im=b.data.images.new(name+label,W,H,alpha=False)
        im.colorspace_settings.name='Non-Color'
        im.pixels.foreach_set(np.dstack([data,np.ones_like(z)]).astype('f').ravel())
        im.filepath_raw=str(D/(im.name+'.png'))
        im.file_format='PNG'
        im.save()
        return im
    norm=bake('Normal',n)
    orm=bake('ORM',np.stack([1-occ,.86-.22*z,np.zeros_like(z)],2))
    b.ops.mesh.primitive_uv_sphere_add(segments=96,ring_count=64,radius=.82,location=((i-1.5)*2,0,.82))
    obj=b.context.object
    b.ops.object.shade_smooth()
    m=b.data.materials.new(name)
    obj.data.materials.append(m)
    m.use_nodes=True
    t=m.node_tree
    bs=t.nodes['Principled BSDF']
    def tex(im,y):
        q=t.nodes.new('ShaderNodeTexImage');q.location=(-950,y);q.image=im;return q
    split=t.nodes.new('ShaderNodeSeparateColor');split.location=(-550,-100)
    t.links.new(tex(orm,-80).outputs[0],split.inputs[0])
    for j,key in [(1,'Roughness'),(2,'Metallic')]:t.links.new(split.outputs[j],bs.inputs[key])
    normal=t.nodes.new('ShaderNodeNormalMap');normal.location=(-500,-420)
    t.links.new(tex(norm,-440).outputs[0],normal.inputs['Color'])
    t.links.new(normal.outputs[0],bs.inputs['Normal'])
    mix=t.nodes.new('ShaderNodeMixRGB');mix.location=(-420,200);mix.blend_type='MULTIPLY';mix.inputs[0].default_value=.65
    base=tex(al,280)
    t.links.new(base.outputs[0],mix.inputs[1]);t.links.new(split.outputs[0],mix.inputs[2])
    t.links.new(mix.outputs[0],bs.inputs['Base Color'])
    if i==1:t.links.new(base.outputs[1],bs.inputs['Alpha'])
b.ops.file.pack_all()
b.ops.wm.save_as_mainfile(filepath=str(root/'ArtSource/Hanbit/CaveMaterials.blend'))
