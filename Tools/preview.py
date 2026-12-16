import bpy as b,numpy as np,json,sys,math
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[1]/'Assets/StreamingAssets'
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene;s.render.engine='CYCLES';s.cycles.samples=32;s.cycles.max_bounces=1;s.cycles.use_denoising=False
s.render.resolution_x=1280;s.render.resolution_y=720;s.render.resolution_percentage=100
s.render.image_settings.file_format='PNG'
s.world=b.data.worlds.new('Light');s.world.use_nodes=True
wt=s.world.node_tree;env=wt.nodes.new('ShaderNodeTexEnvironment');env.image=b.data.images.load(str(P.parent/'Resources/sunrise_2k.hdr'));wt.links.new(env.outputs[0],wt.nodes['Background'].inputs[0]);wt.nodes['Background'].inputs[1].default_value=.85
b.ops.object.light_add(type='SUN');sun=b.context.object;sun.rotation_euler=(.92,-.56,.25);sun.data.energy=4.25;sun.data.angle=.07;sun.data.color=(1,.78,.58)
b.ops.object.camera_add();cam=b.context.object;s.camera=cam;cam.data.lens=30
def point(a,c):
 cam.location=a;cam.rotation_euler=(Vector(c)-Vector(a)).to_track_quat('-Z','Y').to_euler()
point((-4.55,-54.1,1.63),(-7.43,-49.5,1.40))
cache={};groups={}
def vec(v):return np.array([v[k] for k in 'xyz'])
def read(id):
 if id in cache:return cache[id]
 f=P/f'h{id}.bin'
 if not f.exists():f=P/f'm{id}.bin'
 with f.open('rb') as g:
  v,n,uv,t=[np.frombuffer(g.read(int.from_bytes(g.read(4),'little')),dtype).reshape(-1,k) for dtype,k in [('f',3),('f',3),('f',2),('i',3)]]
 v=v.copy();v[:,2]*=-1
 if not t.size:t=np.arange(len(v)).reshape(-1,3)
 cache[id]=v,uv,t[:,::-1]
 return cache[id]
exec((P.parents[1]/'Tools/pose_preview.py').read_text())
for o in json.loads((P/'level0.json').read_text())['objects']:
 m=o['detail']
 if o['motion']==1 or m['decal'] or o['color'][3]<.25:continue
 v,uv,t=read(o['mesh'])
 key=(o['tex'],tuple(o['color']),m['world'],round(o['uv'][0],3),m['water'],round(m['metal'],1),round(m['rough'],1),m['flora'])
 for a in o['instances']:
  p=vec(a['p'])
  if (p[2]>22 or abs(p[0])>55) and len(o['instances'])>8:continue
  M=np.array([vec(a[k]) for k in 'xyz'])
  if np.max(np.abs(M))<.00001:continue
  local=v
  if 505<=o['mesh']<=523 or o['mesh']>=2100:
   local=skin(P,o['mesh'],v,0 if o['enemy']==-1 else 1)
   if o['enemy']==-1:
    theta=math.atan2(1.45,-4.6)
    M=np.array([[math.cos(theta),0,-math.sin(theta)],[0,1,0],[math.sin(theta),0,math.cos(theta)]])
  world=(local@M+p)[:,[0,2,1]]
  g=groups.setdefault(key,[m,[],[],[],0]);g[1].append(world);g[2].append(uv);g[3].append(t+g[4]);g[4]+=len(v)
for key,(d,vs,uvs,ts,_) in groups.items():
 tex,c,project,scale,water,metal,rough,flora=key
 vs=np.concatenate(vs).astype('f');ts=np.concatenate(ts).astype('i');uv=np.concatenate(uvs).copy();uv[:,1]=1-uv[:,1]
 mesh=b.data.meshes.new('Port');mesh.vertices.add(len(vs));mesh.vertices.foreach_set('co',vs.ravel());mesh.loops.add(ts.size);mesh.loops.foreach_set('vertex_index',ts.ravel());mesh.polygons.add(len(ts));mesh.polygons.foreach_set('loop_start',np.arange(len(ts),dtype='i')*3);mesh.update()
 layer=mesh.uv_layers.new();layer.data.foreach_set('uv',uv[ts.ravel()].astype('f').ravel())
 obj=b.data.objects.new('Port',mesh);s.collection.objects.link(obj)
 mat=b.data.materials.new('Surface');obj.data.materials.append(mat);mat.use_nodes=True;tree=mat.node_tree;links=tree.links;bs=tree.nodes.get('Principled BSDF')
 bs.inputs['Base Color'].default_value=[x**2.2 for x in c[:3]]+[1];bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal
 if tex>=0:
  node=tree.nodes.new('ShaderNodeTexImage');node.image=b.data.images.load(str(P/d.get('a',f't{tex}.png')),check_existing=True)
  if project:
   node.projection='BOX';node.projection_blend=.14;coord=tree.nodes.new('ShaderNodeTexCoord');mp=tree.nodes.new('ShaderNodeVectorMath');mp.operation='SCALE';mp.inputs['Scale'].default_value=scale;links.new(coord.outputs['Object'],mp.inputs[0]);links.new(mp.outputs[0],node.inputs[0])
  mix=tree.nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1;mix.inputs[2].default_value=[x for x in c[:3]]+[1]
  links.new(node.outputs[0],mix.inputs[1]);links.new(mix.outputs[0],bs.inputs['Base Color']);links.new(node.outputs[1],bs.inputs['Alpha'])
  if d.get('n') and project:
   texn=tree.nodes.new('ShaderNodeTexImage');texn.image=b.data.images.load(str(P/d['n']),check_existing=True);texn.image.colorspace_settings.name='Non-Color';texn.projection='BOX';texn.projection_blend=.14;links.new(mp.outputs[0],texn.inputs[0])
   norm=tree.nodes.new('ShaderNodeNormalMap');norm.inputs['Strength'].default_value=.28;links.new(texn.outputs[0],norm.inputs['Color']);links.new(norm.outputs[0],bs.inputs['Normal'])
 if flora:bs.inputs['Base Color'].default_value=(.07,.105,.03,1)
 if water:
  bs.inputs['Roughness'].default_value=.13;bs.inputs['Metallic'].default_value=.85
  noise=tree.nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=180
  bump=tree.nodes.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.32;bump.inputs['Distance'].default_value=.042;links.new(noise.outputs[0],bump.inputs['Height']);links.new(bump.outputs[0],bs.inputs['Normal'])
font=b.data.fonts.load(str(P.parent/'Resources/Title.ttf'))
for l in json.loads((P/'level0.json').read_text())['labels']:
 a=l['t'];x,y,z=vec(a['p'])
 if z>-25 or a['z']['z']<.98:continue
 curve=b.data.curves.new('Sign','FONT');curve.font=font;curve.body=l['text'];curve.size=l['size']*1.24;curve.align_x='CENTER';curve.align_y='CENTER';curve.extrude=.002
 obj=b.data.objects.new('Sign',curve);s.collection.objects.link(obj);obj.location=(x,z-.012,y);obj.rotation_euler=(math.pi/2,0,0)
s.render.filepath='/tmp/vest.png';b.ops.render.render(write_still=True)
