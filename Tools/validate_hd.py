from pathlib import Path
import json,numpy as np
from PIL import Image
P=Path(__file__).resolve().parents[1]/'Assets/StreamingAssets'
def read(path):
 with path.open('rb') as f:
  v,n,uv,tri=[np.frombuffer(f.read(int.from_bytes(f.read(4),'little')),dtype).reshape(-1,k) for dtype,k in [('f',3),('f',3),('f',2),('i',3)]]
  assert len(v)==len(n)==len(uv) and not f.read(1)
  assert np.isfinite(v).all() and np.isfinite(n).all() and np.isfinite(uv).all()
  if len(tri):assert tri.min()>=0 and tri.max()<len(v)
  return v,len(tri) or len(v)//3
allmesh={};images=set()
for f in sorted(P.glob('level*.json')):
 d=json.loads(f.read_text());groups=0
 for o in d['objects']:
  m=o['detail'];i=o['mesh'];a=o['instances']
  if len(a)>5:
   groups+=1
   assert len({str(item) for item in a})>1,(f,i,'collapsed transforms')
  for key in ('a','n','r'):
   if m.get(key): images.add(m[key])
  if i in allmesh:continue
  v,low=read(P/f'm{i}.bin');high=low
  color=P/f'v{i}.bin'
  if color.exists():assert color.stat().st_size==len(v)*4
  if m['high']:
   u,high=read(P/f'h{i}.bin')
   assert high>low and (np.abs(u).max(axis=0)<=np.abs(v).max(axis=0)+.08).all()
  allmesh[i]=(low,high)
 print(f.name,groups,'placement groups verified')
for name in images:
 with Image.open(P/name) as im: im.verify()
print(len(images),'maps',np.sum(list(allmesh.values()),axis=0),'triangles')
