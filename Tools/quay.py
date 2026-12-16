"""Create the abandoned check-in area using metre units in Unity space."""
from pathlib import Path
import math,json,struct,collections
import numpy as np
P=Path(__file__).resolve().parents[1]/'Assets/StreamingAssets'
path=P/'level0.json'
level=json.loads(path.read_text())
level['objects']=[o for o in level['objects'] if not o.get('quay')]
level['labels']=[l for l in level['labels'] if not l.get('quay')]
level['boxes']=[l for l in level['boxes'] if not l.get('quay')]
level['notes']=[l for l in level['notes'] if l['title']!='Посадочный талон № 017']
def xyz(p):return dict(zip('xyz',map(float,p)))
def pose(p,scale=(1,1,1)):
 return {'p':xyz(p),**{k:xyz(v) for k,v in zip('xyz',np.diag(scale))}}
def sign(p,text,size):
 level['labels'].append(dict(quay=True,t=pose(p),text=text,size=size))
palette={'iron':('35454a',11),'amber':('ef9328',12),'silver':('adbab9',11),'orange':('ef5319',-1),'ivory':('f6e5bb',-1),'blue':('235465',-1),'black':('181f23',-1),'wine':('903f31',-1),'hide':('955a33',6),'strap':('393935',-1),'teal':('27747a',-1),'rope':('c4a16d',-1)}
groups=collections.defaultdict(lambda:[[],[],[]])
def unit(v):return v/max(np.linalg.norm(v),1e-9)
def patch(mat,rows,normals):
 v,n,t=groups[mat];k=len(v);h,w=rows.shape[:2]
 v.extend(rows.reshape(-1,3));n.extend(normals.reshape(-1,3))
 for j in range(h-1):
  for i in range(w-1):
   a=k+j*w+i
   for tri in [(a,a+1,a+w),(a+1,a+w+1,a+w)]:
    x,y,z=tri
    if np.dot(np.cross(v[y]-v[x],v[z]-v[x]),n[x])<0:tri=tri[::-1]
    t.append(tri)
def box(p,size,mat,r=.01):
 p=np.array(p);extent=np.array(size)*.5;r=min(r,min(extent)*.85);inner=extent-r
 for axis in range(3):
  a,b=(axis+1)%3,(axis+2)%3
  for sign in [-1,1]:
   def span(i):return [-extent[i],-inner[i],inner[i],extent[i]]
   grid=np.zeros((4,4,3));grid[:,:,axis]=sign*extent[axis];grid[:,:,a],grid[:,:,b]=np.meshgrid(span(a),span(b))
   core=np.clip(grid,-inner,inner);n=grid-core;n/=np.linalg.norm(n,axis=2)[:,:,None]
   patch(mat,p+core+n*r,n)
def tube(points,r,mat,sides=12):
 pts=np.array(points,float);u=None;rows=[];norm=[]
 for i,p in enumerate(pts):
  d=unit(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)])
  if u is None:u=np.eye(3)[np.argmin(abs(d))]
  u=unit(u-np.dot(u,d)*d);v=np.cross(d,u)
  a=np.linspace(0,2*np.pi,sides+1)[:,None]
  n=u*np.cos(a)+v*np.sin(a);rows.append(p+n*r);norm.append(n)
 patch(mat,np.array(rows),np.array(norm))
def line(a,b,r,m):tube([a,b],r,m)
def lifering(x,y,z):
 box((x,y,z+.115),(.84,.89,.065),'iron',.028)
 for a in range(8):
  angles=np.linspace(a*np.pi/4-.15,(a+1)*np.pi/4-.15,13)
  tube([(x+.305*math.cos(t),y+.305*math.sin(t),z) for t in angles],.082,'orange',20)
 for a in range(4):
  angles=np.linspace(a*np.pi/2-.155,a*np.pi/2+.155,8)
  tube([(x+.305*math.cos(t),y+.305*math.sin(t),z) for t in angles],.085,'ivory',20)
  angles=np.linspace(a*np.pi/2,(a+1)*np.pi/2,21)
  tube([(x+(.365+.075*abs(math.sin(2*t)))*math.cos(t),y+(.365+.075*abs(math.sin(2*t)))*math.sin(t),z-.016) for t in angles],.013,'rope')
 for s in [-1,1]:
  box((x+s*.27,y-.74,z+.13),(.041,1.46,.067),'silver')
def bag(x,y,z,w,h,d,mat):
 box((x,y+h/2,z),(w,h,d),mat,.067)
 for k in [-1,1]:
  dx=x+k*w*.32
  box((dx,y+h/2,z),(.038,h+.008,d+.012),'strap')
  box((dx,y+h*.71,z-d/2-.01),(.054,.064,.01),'silver')
  box((dx,y+h*.71,z-d/2-.016),(.032,.038,.01),'black')
  box((dx,y+.02,z),(.064,.046,d*.73),'black')
 tube([(x-.095,y+h,z),(x-.094,y+h+.055,z),(x-.07,y+h+.077,z),(x+.07,y+h+.077,z),(x+.095,y+h+.055,z),(x+.095,y+h,z)],.014,'hide')
 box((x+.043,y+h*.85,z-d/2-.011),(.083,.13,.008),'ivory')
def post(x,z):
 box((x,.026,z),(.34,.052,.34),'black')
 line((x,.035,z),(x,1.05,z),.042,'silver')
 line((x,.92,z),(x,1.09,z),.064,'amber')
 box((x,1.10,z),(.119,.043,.119),'iron')
def queue(x,z,count):
 for i in range(count):
  a=x+i*1.75;post(a,z)
  if i:
   tube([(a-1.75+1.75*t,1-.19*math.sin(t*math.pi),z) for t in np.linspace(0,1,18)],.025,'wine')
 level['boxes'].append(dict(quay=True,**pose((x+(count-1)*.875,.51,z),((count-1)*1.75+.28,1.02,.24))))
lifering(-3.5,1.48,-56.29)
lifering(3.5,1.48,-56.29)
for x in [-3.5,3.5]:
 for j in range(4):box((x,.16+j*.23,-56),(.263,.092,.263),'amber')
box((-8.32,1.44,-49.27),(2.45,2.88,.135),'teal',.04)
box((-8.32,2.84,-49.37),(2.5,.09,.096),'amber')
box((-8.32,1.12,-49.37),(2.29,1.31,.094),'iron')
sign((-8.32,2.42,-49.356),'СЕВЕРНЫЙ ПОРТ',.215)
sign((-8.32,2.02,-49.356),'ЭВАКУАЦИЯ   /   04',.149)
for j,msg in enumerate(['05:20    МАЯК         УШЁЛ','05:45    СЕВЕР        ОТМЕНА','06:10    ВОСТОК      ОТМЕНА','06:40    БЕРЕГ         — — —']):
 sign((-8.32,1.59-.238*j,-49.43),msg,.119)
level['boxes'].append(dict(quay=True,**pose((-8.32,1.44,-49.27),(2.45,2.88,.18))))
bag(-8.88,.02,-49.73,.82,.4,.45,'wine')
bag(-8.84,.435,-49.73,.62,.28,.34,'hide')
bag(-8.07,.02,-49.67,.43,.7,.31,'blue')
bag(-7.48,.02,-49.75,.61,.34,.36,'teal')
level['boxes'].append(dict(quay=True,**pose((-8.27,.32,-49.71),(2.12,.64,.42))))
level['notes'].append({'title':'Посадочный талон № 017','p':xyz((-8.1,.55,-49.75)),'note':'На обороте детским почерком выведено «Папа чинит катер. Он успеет». Время отправления зачёркнуто дважды. Под штампом проступает номер четвёртого поста.'})
queue(-12.1,-51.8,4)
queue(-11.95,-53.48,3)
for i in range(5):
 x=1.55-i*1.38
 box((x,.013,-52.4),(.83,.012,.09),'amber',.002)
for x in [-4.75,-4.55]:
 box((x,.013,-52.4),(.12,.015,1.1),'amber',.003)
for key,(v,n,t) in groups.items():
 idx=2000+list(palette).index(key)
 v=np.array(v);n=np.array(n);t=np.array(t)
 c,tex=palette[key];uv=np.column_stack([v[:,0]+v[:,2]*.59,v[:,1]+v[:,2]*.78])
 v[:,2]*=-1;n[:,2]*=-1
 with (P/f'm{idx}.bin').open('wb') as f:
  for arr,dt in zip([v,n,uv,t],['f','f','f','i']):
   buf=arr.astype(dt).tobytes();f.write(struct.pack('<I',len(buf))+buf)
 detail=dict(metal=.42 if key in ['silver','iron'] else .05,rough=.5,flora=False,decal=False,water=False,world=True,high=False,path='',normal='',arm='',kind='Quay')
 if tex>=0:
  detail.update(next(o['detail'] for o in level['objects'] if o['tex']==tex))
  detail.update(high=False,world=True,kind='Quay')
 level['objects'].append(dict(quay=True,detail=detail,tex=tex,mesh=idx,color=[int(c[k:k+2],16)/255 for k in (0,2,4)]+[1],uv=[1.35,1.35],enemy=-1,motion=0,instances=[pose((0,0,0))]))
path.write_text(json.dumps(level,ensure_ascii=False,separators=(',',':')))
print(len(groups),sum(len(g[2]) for g in groups.values()),'triangles')
# Fitted high visibility tabard. Stitch lines follow the profile through the shoulders.
groups.clear()
rows=np.array([[.89,.199,.151,-.028],[.94,.187,.14,-.038],[1.02,.161,.119,-.056],[1.10,.153,.122,-.063],[1.16,.156,.137,-.063],[1.23,.166,.144,-.061],[1.31,.174,.125,-.040],[1.35,.177,.109,-.023],[1.39,.161,.091,-.008],[1.428,.108,.079,.007],[1.45,.074,.068,.014]])
def jacket(y,a,lift=0):
 w,r,z=[np.interp(y,rows[:,0],rows[:,j]) for j in (1,2,3)];z=-z;w+=.006;r+=.011
 a=np.asarray(a)
 ripple=.0023*np.sin(17*a+y*9)+.001*np.sin(31*a-y*18)
 return np.stack(((w+lift+ripple)*np.sin(a),np.full_like(a,y),z+(r+lift+ripple)*np.cos(a)),axis=-1)
def panel(mat,angles,heights,lift=0):
 grid=np.array([jacket(y,angles,lift) for y in heights])
 n=np.cross(np.gradient(grid,axis=1),np.gradient(grid,axis=0))
 n/=np.maximum(np.linalg.norm(n,axis=2)[:,:,None],1e-8)
 patch(mat,grid,n)
full=np.linspace(0,2*math.pi,81)
panel('orange',full,np.linspace(.89,1.45,62))
for y in [.998,1.082]:
 panel('ivory',full,np.linspace(y,y+.035,6),.0025)
for y in [.89,1.437]:
 panel('black',full,np.linspace(y,y+.013,4),.003)
for a in [.58,-.58,math.pi-.58,math.pi+.58]:
 panel('ivory',np.linspace(a-.132,a+.132,9),np.linspace(1.116,1.438,37),.003)
panel('black',np.linspace(-.05,.05,5),np.linspace(.89,1.45,52),.005)
panel('silver',np.linspace(-.011,.011,3),np.linspace(.91,1.439,52),.006)
panel('iron',np.linspace(-.97,-.24,15),np.linspace(1.186,1.257,9),.009)
panel('ivory',np.linspace(-.87,-.32,15),np.linspace(1.198,1.242,7),.011)
panel('teal',np.linspace(-.85,-.35,15),np.linspace(1.225,1.237,4),.012)
panel('black',np.linspace(.36,.79,11),np.linspace(1.201,1.301,15),.01)
for y in np.linspace(1.236,1.28,6):
 panel('iron',np.linspace(.41,.74,7),[y,y+.003],.012)
for a in [-.63,.63]:
 panel('hide',np.linspace(a-.32,a+.32,11),np.linspace(.91,.98,6),.009)
 panel('strap',np.linspace(a-.32,a+.32,11),np.linspace(.958,.979,5),.011)
def body(mid):
 with (P/f'm{mid}.bin').open('rb') as f:
  v=np.frombuffer(f.read(int.from_bytes(f.read(4),'little')),'f').reshape(-1,3).copy()
 v[:,2]*=-1
 return v,np.fromfile(P/f'bones{mid}.bin',dtype='u1').reshape(-1,20)[:len(v)]
models=[body(510),body(511)]
rest=np.vstack([m[0] for m in models]);skin=np.vstack([m[1] for m in models])
valid=(abs(rest[:,0])<.127)&(rest[:,1]>.87)&(rest[:,1]<1.45)
rest=rest[valid];skin=skin[valid]
bins=np.linspace(.89,1.45,75)
anchor=[]
for y in bins:
 dist=(rest[:,0]**2*.3+(rest[:,1]-y)**2*3+(rest[:,2]-.018)**2*.025)
 anchor.append(skin[dist.argmin()])
for j,(key,(v,n,t)) in enumerate(groups.items()):
 idx=2100+j
 v=np.asarray(v);n=np.asarray(n);t=np.asarray(t)
 weights=np.asarray(anchor)[abs(v[:,1,None]-bins).argmin(1)]
 (P/f'bones{idx}.bin').write_bytes(weights.tobytes())
 uv=np.column_stack([np.arctan2(v[:,0],v[:,2]+.04),v[:,1]])
 v[:,2]*=-1;n[:,2]*=-1
 with (P/f'm{idx}.bin').open('wb') as f:
  for arr,dt in zip([v,n,uv,t],['f','f','f','i']):
   buf=arr.astype(dt).tobytes();f.write(struct.pack('<I',len(buf))+buf)
 c=palette[key][0]
 detail=dict(metal=.04,rough=.7,flora=False,decal=False,water=False,world=False,high=False,path='',normal='',arm='',kind='Vest')
 level['objects'].append(dict(quay=True,detail=detail,tex=-1,mesh=idx,color=[int(c[k:k+2],16)/255 for k in (0,2,4)]+[1],uv=[1,1],enemy=-1,motion=0,instances=[pose((-6,.05,-49.5))]))
path.write_text(json.dumps(level,ensure_ascii=False,separators=(',',':')))
