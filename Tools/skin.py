from pathlib import Path
import numpy as np,sys
src=Path(sys.argv[1])
dst=Path(__file__).resolve().parents[1]/'Assets/StreamingAssets'
for j in range(3):
 raw=(src/f'rig{j}.bin').read_bytes()
 frames=np.frombuffer(raw,'f').reshape(4,32,21,7)
 assert np.isfinite(frames).all() and np.allclose(np.linalg.norm(frames[:,:,:,3:],axis=-1),1,atol=.0001)
 print('rig',j, np.ptp(frames,axis=1).max(axis=(1,2)))
 (dst/f'rig{j}.bin').write_bytes(raw)
for i in range(505,524):
 with open(dst/f'm{i}.bin','rb') as f:
  v,n,uv,t=[np.frombuffer(f.read(int.from_bytes(f.read(4),'little')),dtype).reshape(-1,k) for dtype,k in [('f',3),('f',3),('f',2),('i',3)]]
 data=(src/f'weights{i}.raw').read_bytes()
 assert np.array_equal(np.frombuffer(data,'f',v.size).reshape(v.shape),v)
 ids=np.frombuffer(data,'i',4*len(v),v.nbytes).reshape(-1,4)
 w=np.frombuffer(data,'f',offset=7*4*len(v)).reshape(-1,4)
 assert ids.min()>=0 and ids.max()<21
 weights=np.zeros((len(v),21),'f')
 np.add.at(weights,(np.arange(len(v))[:,None],ids),w)
 edges=np.sort(np.stack([t[:,[0,1]],t[:,[1,2]],t[:,[2,0]]],axis=1).reshape(-1,2),axis=1)
 a,b=np.unique(edges,axis=0).T
 weights=np.vstack((weights,(weights[a]+weights[b])*.5))
 assert len(weights)*12==int.from_bytes((dst/f'h{i}.bin').read_bytes()[:4],'little')
 idx=weights.argsort(axis=1)[:,::-1][:,:4]
 selected=np.take_along_axis(weights,idx,axis=1)
 assert (selected.sum(axis=1)>.9).all()
 selected/=selected.sum(axis=1,keepdims=True)
 (dst/f'bones{i}.bin').write_bytes(np.hstack([idx.astype('u1'),selected.view('u1')]).tobytes())
