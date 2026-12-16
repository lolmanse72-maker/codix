import numpy as np
def skin(P,mid,v,clip=0,frame=4):
 rig=0 if mid<512 or mid>=2100 else 1 if mid<518 else 2
 keys=np.fromfile(P/f'rig{rig}.bin',dtype='f').reshape(4,32,21,7)[clip,frame]
 w=np.fromfile(P/f'bones{mid}.bin',dtype='u1').reshape(-1,20)
 idx=w[:,:4];weights=w[:,4:].copy().view('f')
 frames=keys[idx];q=frames[:,:,3:6];p=v[:,None,:]
 t=2*np.cross(q,p)
 return np.sum((p+frames[:,:,:3]+frames[:,:,6:]*t+np.cross(q,t))*weights[:,:,None],axis=1)
