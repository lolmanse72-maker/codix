"""After export.gd: restore full resolution materials and bake close-up geometry."""
import sys,json,struct,zipfile,collections
from pathlib import Path
import numpy as np
from PIL import Image
import io
P=Path(__file__).resolve().parents[1]/'Assets/StreamingAssets'
Z=zipfile.ZipFile(sys.argv[1])
def read(id):
 with (P/f'm{id}.bin').open('rb') as f:
  return [np.frombuffer(f.read(int.from_bytes(f.read(4),'little')),dtype).reshape(-1,n) for dtype,n in [('f',3),('f',3),('f',2),('i',3)]]
def write(id,parts):
 with (P/f'h{id}.bin').open('wb') as f:
  for part,typ in zip(parts,['f','f','f','i']):
   buf=np.asarray(part,dtype=typ).tobytes()
   f.write(struct.pack('<I',len(buf))+buf)
def bevel(v,n,uv,tri):
 # Sample six tangent patches of a rounded cuboid. Preserve each UV island.
 extent=np.ptp(v,axis=0)*.5
 if len(v)!=24 or min(extent)<.015 or max(extent)>45: return
 radius=min(.047,min(extent)*.23)
 center=v.mean(0)
 core=extent-radius
 verts=[];norms=[];tex=[];faces=[]
 for axis in range(3):
  a,b=(axis+1)%3,(axis+2)%3
  for sign in [-1,1]:
   face=np.where(n[:,axis]*sign>.99)[0]
   if len(face)!=4:return
   basis=np.column_stack((v[face,a],v[face,b],np.ones(4)))
   mapping=np.linalg.lstsq(basis,uv[face],rcond=None)[0]
   start=len(verts)
   def steps(k):return [-extent[k],-core[k]-.41421356*radius,-core[k],core[k],core[k]+.41421356*radius,extent[k]]
   for y in steps(b):
    for x in steps(a):
     q=np.zeros(3);q[axis]=extent[axis]*sign;q[a]=x;q[b]=y
     base=np.clip(q,-core,core);normal=(q-base)/np.linalg.norm(q-base)
     p=base+radius*normal+center
     verts.append(p);norms.append(normal);tex.append([p[a],p[b],1]@mapping)
   for j in range(5):
    for i in range(5):
     k=start+j*6+i
     for row in [[k,k+6,k+1],[k+1,k+6,k+7]]:faces.append(row if sign>0 else row[::-1])
 return verts,norms,tex,faces
def smooth(v,n,uv,tri):
 # Project edge midpoints onto both endpoint tangent planes. Shared edges use identical samples.
 if len(tri)==0 or len(tri)>32000:return
 edges=np.sort(np.stack([tri[:,[0,1]],tri[:,[1,2]],tri[:,[2,0]]],axis=1).reshape(-1,2),axis=1)
 pairs,idx=np.unique(edges,axis=0,return_inverse=True)
 a,b=pairs.T;mid=(v[a]+v[b])*.5
 dp=v[b]-v[a]
 dots=(n[a]*n[b]).sum(1)
 offset=((dp*n[b]).sum(1)[:,None]*n[b]-(dp*n[a]).sum(1)[:,None]*n[a])*.125
 mid+=offset*np.clip((dots-.4)/.4,0,1)[:,None]
 normals=n[a]+n[b];normals/=np.maximum(1e-6,np.linalg.norm(normals,axis=1,keepdims=True))
 A,B,C=tri.T;D,E,F=(idx.reshape(-1,3)+len(v)).T
 return np.vstack([v,mid]),np.vstack([n,normals]),np.vstack([uv,(uv[a]+uv[b])*.5]),np.concatenate([np.array(t).T for t in [(A,D,F),(D,B,E),(F,E,C),(D,E,F)]])
counts=collections.Counter();detail={};stats={};files={};sizes={}
for file in sorted(P.glob('level*.json')):
 d=json.loads(file.read_text())
 for o in d['objects']:
  m=o['detail'];id=o['mesh'];t=o['tex']
  path=m['path'].replace('res://','')
  m['flora']='uniform float gust' in m.get('shader','')
  m['decal']='depth_draw_never' in m.get('shader','') or 'float edge' in m.get('shader','')
  if m['flora']:o['color']=[1,1,1,1]
  if m['decal']:o['color']=[.22,.25,.21,1]
  if m['water']:o['color']=[.055,.15,.18,1]
  if t>=0:
   for key,prefix in [('path','a'),('normal','n'),('arm','r')]:
    src=m[key].replace('res://','')
    if src not in Z.NameToInfo:continue
    name=f'{prefix}{t}'+Path(src).suffix
    if name not in files:
     data=Z.read(src);size=Image.open(io.BytesIO(data)).size
     if key=='path':sizes[t]=size
     if key=='path' and max(size)<=1024 and src.endswith('.png'):continue
     (P/name).write_bytes(data);files[name]=src;counts[key]+=1
    m[prefix]=name
   m['packed']='_arm_' in m['arm']
  if id not in stats:
   parts=read(id);lo=len(parts[3]) or len(parts[0])//3
   hi=None
   if not (P/f'v{id}.bin').exists():
    if m['kind']=='BoxMesh' and len(o['instances'])<=30:hi=bevel(*parts)
    elif m['kind']=='ArrayMesh' and any(x in path for x in ('/infected/','/survivors/','/hands/')):hi=smooth(*parts)
   if hi:
    write(id,hi);counts[m['kind']]+=1
   stats[id]=(lo,len(hi[3]) if hi else lo)
  m['high']=stats[id][1]>stats[id][0]
 file.write_text(json.dumps(d,ensure_ascii=False,separators=(',',':')))
print(counts, 'unique triangles before/after',np.sum(list(stats.values()),axis=0),'2K+',sum(max(x)>=2048 for x in sizes.values()))
