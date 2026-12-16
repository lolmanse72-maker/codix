from pathlib import Path
import json,numpy as np
from pose_preview import skin
P=Path(__file__).resolve().parents[1]/'Assets/StreamingAssets'
d=json.loads((P/'level0.json').read_text())
for f in sorted(P.glob('bones*.bin')):
 i=int(f.stem[5:]); mesh=P/f'h{i}.bin'
 if not mesh.exists():mesh=P/f'm{i}.bin'
 with mesh.open('rb') as stream:v=np.frombuffer(stream.read(int.from_bytes(stream.read(4),'little')),'f').reshape(-1,3).copy()
 v[:,2]*=-1
 w=np.fromfile(f,'u1').reshape(-1,20)
 assert len(v)==len(w) and w[:,:4].max()<21 and np.allclose(w[:,4:].copy().view('f').sum(1),1,atol=.001)
 for clip in range(1 if i>=2100 else 4):
  for frame in [0,8,16,24]:
   samples=skin(P,i,v,clip,frame)
   assert np.isfinite(samples).all() and np.abs(samples).max()<2.5
print('Skinning checked:',len(list(P.glob('bones*.bin'))),'surfaces')
def v(a):return np.array([a[k] for k in 'xyz'])
# Test capsule clearance along the gangway and walk to the witness, ignoring walkable floors.
route=[[8.62,1.03,-57.12],[4.2,0,-57.12],[0,0,-56.7],[-4.4,0,-52.4],[-5.8,0,-50.7]]
for start,end in zip(route,route[1:]):
 for pt in np.linspace(start,end,80):
  for b in d['boxes']:
   axes=np.array([v(b[k]) for k in 'xyz']);size=np.linalg.norm(axes,axis=1)
   if np.any(size<.001):continue
   if abs(axes[1,1])/size[1]>.72 and size[1]<.36 and (pt-v(b["p"]))@(axes[1]/size[1])>=size[1]/2-.36:continue
   if v(b['p'])[1]+size[1]/2<=pt[1]+.36 or v(b['p'])[1]-size[1]/2>pt[1]+1.78:continue
   local=(axes/size[:,None])@(pt-v(b['p']))
   assert np.linalg.norm(np.maximum(0,(np.abs(local)-size/2)[[0,2]]))>.32,(pt,b)
assert np.linalg.norm(v(d['targets'][0])-route[-1])<2.65
print('Route to Mara: 320 samples clear')
