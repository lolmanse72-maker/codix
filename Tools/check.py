from pathlib import Path
import struct,math,json,array,sys
root=Path(__file__).resolve().parents[1]/'Assets'
p=root/'StreamingAssets'
meshes=set()
textures=set()
for i in range(3):
 d=json.loads((p/f'level{i}.json').read_text())
 assert len(d['targets'])==4 and len(d['crates'])==[4,3,3][i]
 assert d['gates'] and bool(d['ferry'])==(i==2)
 assert all(0<=k<len(d['boxes']) for k in d['gates']+d['ferry'])
 assert set(o['enemy'] for o in d['objects'])==set(range(-1,len(d['enemies'])))
 for o in d['objects']:
  meshes.add(o['mesh'])
  if o['tex']>=0: textures.add(o['tex'])
  for a in o['instances']:
   assert all(math.isfinite(x) for v in a.values() for x in v.values())
 print(i,len(d['boxes']),'boxes',sum(len(o['instances']) for o in d['objects']),'surface instances')
for m in meshes:
 with (p/f'm{m}.bin').open('rb') as f:
  data=[]
  for unit in [12,12,8,4]:
   size=struct.unpack('<I',f.read(4))[0]
   b=f.read(size)
   assert len(b)==size and size%unit==0
   data.append(size//unit)
  assert not f.read(1)
  assert data[0]==data[1]==data[2] and (data[3] or data[0])%3==0
  if b: assert max(array.array('I',b))<data[0]
for t in textures:
 assert (p/f't{t}.png').read_bytes().startswith(b'\x89PNG')
print(len(meshes),'meshes',len(textures),'textures')
s=json.loads((p/'story.json').read_text())
assert len(s['shots'])==5 and len(s['gear'])==31 and len(s['endings'])==2
assert all(len(c['options'])==3 and all(x['lines'] and x['record'] for x in c['options']) for c in s['chapters'])
lines=[line for c in s['chapters']+s['endings'] for line in c.get('intro',[])+c['message']]
print('Matching radio clips:',sum((root/'Resources'/(l['clip']+'.ogg')).exists() for l in lines),'/',len(lines))
