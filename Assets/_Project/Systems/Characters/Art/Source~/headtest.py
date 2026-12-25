import sys,os,math,time
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy; from sculpt import *; import heads; from mathutils import Vector
def setcol(o,c):
    a=o.data.color_attributes.new('col','FLOAT_COLOR','POINT'); a.data.foreach_set('color',np.concatenate([c**2.2,np.ones((len(c),1))],1).astype(np.float32).ravel())
def mat():
    m=bpy.data.materials.new('v'); m.use_nodes=True; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); v=nt.nodes.new('ShaderNodeVertexColor'); v.layer_name='col'; nt.links.new(v.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.55; b.inputs['Subsurface Weight'].default_value=0; return m
def show(out,fov=26,res=(560,600),angles=((0,1.0),(-35,1),(-90,1)),target=(0,0,.09),dist=.95):
    sc=bpy.context.scene; w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.75,.72,.70,1); bg.inputs[1].default_value=.6
    for r,e in (((.8,.1,.6),3),((1.1,0,-1.1),.9)):
        l=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN')); l.data.energy=e; l.data.angle=.15; l.rotation_euler=r; sc.collection.objects.link(l)
    c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; sc.view_settings.view_transform='Standard'
    sc.render.engine='CYCLES'; sc.cycles.samples=20; sc.cycles.use_denoising=True
    try:
        p=bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type='OPTIX'; p.get_devices()
        for d in p.devices: d.use=d.type=='OPTIX'
        sc.cycles.device='GPU'
    except Exception as e: print('gpu yok',e)
    sc.render.resolution_x,sc.render.resolution_y=res
    for i,(a,_) in enumerate(angles):
        t=Vector(target); r=math.radians(a); c.location=t+Vector((math.sin(r),-math.cos(r),.06))*dist; c.rotation_euler=(t-c.location).to_track_quat('-Z','Y').to_euler(); c.data.angle=math.radians(fov)
        sc.render.filepath=out+'_%d.png'%i; bpy.ops.render.render(write_still=True)
def rows(out,n,w,sc):
    import mathutils
    objs=[o for o in bpy.data.objects if o.type=='MESH']
    piv={}
    base={o:(o.location.copy()) for o in objs}
    first=True
    for i,a in enumerate((0,-40,-90)):
        for o in objs:
            k=round((o.location.x)/.36) if False else o['k']; c=mathutils.Vector((k*.36,0,0)); r=mathutils.Matrix.Rotation(math.radians(-a),4,'Z'); d=base[o]-c; o.location=c+r.to_3x3()@d; o.rotation_euler=(0,0,math.radians(-a))
        if first: show(out,fov=2,res=(400*n,460),angles=(),target=(sc,0,.085)); first=False
        sc_=bpy.context.scene; cam=sc_.camera; cam.data.type='ORTHO'; cam.data.ortho_scale=w; cam.location=(sc,-3,.085); cam.rotation_euler=(math.pi/2,0,0); sc_.render.filepath=out+'_%d.png'%i; bpy.ops.render.render(write_still=True)
        if i==0:  # siyah siluet
            k=bpy.data.materials.new('k'); k.use_nodes=True; nt=k.node_tree; e=nt.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value=(0,0,0,1); nt.links.new(e.outputs[0],next(n for n in nt.nodes if n.type=='OUTPUT_MATERIAL').inputs[0]); sc_.view_layers[0].material_override=k; sc_.cycles.samples,q=4,sc_.cycles.samples; sc_.render.filepath=out+'_s.png'; bpy.ops.render.render(write_still=True); sc_.view_layers[0].material_override=None; sc_.cycles.samples=q
PLAIN={'plaid_cap':(.36,.31,.31),'polka':(.78,.14,.14),'bandana':(.62,.10,.12),'OUTFIT':(.12,.46,.45),'BAND':(.96,.92,.85)}
def colour(c,x,f,z):
    import cast,wardrobe
    if callable(c): return c(x,f,z)
    if isinstance(c,str) and c in cast.HAT: return cast.HAT[c](wardrobe)[0](x,f,z)
    return np.tile(np.array(PLAIN.get(c,c) if isinstance(c,str) else c,float),(len(x),1))
def build(name,dx,m):
    import people; Q=people.FACES[name]; F,P=heads.head(Q['face']); S=heads.Scalp(P); made=[]; cage=heads.Cage(P,Q.get('cage'))
    def put(n,F,c,off=(0,0,0)):
        o=to_object(n,F); x,f,z=coords(o.data)
        if off[0]: q=cage(x+off[0],f,z); o.data.vertices.foreach_set('co',np.stack([q[0]-off[0],-q[1],q[2]],1).astype(np.float32).ravel()); o.data.update()
        elif cage.on: q=cage(x,f,z,n in ('frame','lens')); o.data.vertices.foreach_set('co',np.stack([q[0],-q[1],q[2]],1).astype(np.float32).ravel()); o.data.update()
        setcol(o,colour(c,x,f,z)); o.data.materials.append(m); o.location=(dx+off[0],0,0); o['k']=round(dx/.36); made.append(o); return o
    put('bas',F,lambda x,f,z:heads.face_paint(P,x,f,z,Q['skin'],Q.get('lips',tuple(np.array(Q['skin'])*(.84,.62,.60))),Q.get('blush',.5),Q.get('stubble'),Q.get('freckles',0),Q.get('lash',.35)))
    E,paint,c=heads.eyeball(P,Q['iris'])
    put('g',E,paint); e=put('g',E,paint,(-2*c[0],0,0))
    for n,(F,c,k) in {**people.hair(name,S,P),**people.headgear(name,S,P)}.items(): put(n,F,c)
    return made
if __name__=='__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True); t=time.time(); m=mat(); a=sys.argv[sys.argv.index('--')+1:]
    for i,n in enumerate(a[1:]): build(n,i*.36,m); print(n,round(time.time()-t,1))
    n=len(a)-1; w=.36*n
    sc=(n-1)*.18
    show(a[0],fov=math.degrees(2*math.atan(w/2/2.2)),res=(int(400*n),460),angles=((0,1),(-38,1),(-90 if n==1 else 180,1)),target=(sc,0,.085),dist=2.2) if n==1 else rows(a[0],n,w,sc)
