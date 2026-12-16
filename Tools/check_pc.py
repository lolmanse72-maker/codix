"""Check all first-person exports, sound variants and game data for the PC build."""
from pathlib import Path
from struct import unpack
from io import BytesIO
import json
import wave
from hashlib import sha256
assets=Path(__file__).resolve().parents[1]/'Assets'
data=assets/'StreamingAssets'
audio=assets/'Resources/PC'
story=json.loads((data/'story.json').read_text())
families={g['style'] for g in story['gear']}
assert len(families)==12
for family in families:
    f=BytesIO((data/'Desktop'/(family+'.bin')).read_bytes())
    height,end,optic=unpack('<ffB',f.read(9))
    assert .05<height<.25 and .2<end<.9 and optic in (0,1,2)
    groups=set()
    while f.tell()<len(f.getbuffer()):
        name=f.read(f.read(1)[0]).decode()
        key=f.read(f.read(1)[0]).decode()
        groups.add(name)
        r,g,b,count,size=unpack('<3fii',f.read(20))
        assert 0<count<65536 and size%3==0
        f.seek(count*32,1)
        assert max(unpack('<%dI'%size,f.read(size*4)))<count
    assert {'ReceiverModel','SupportHandModel','RightHandModel'}<=groups
    assert (audio/('reload_'+family+'.wav')).exists()
    assert len({sha256((audio/f'shot_{family}_{i}.wav').read_bytes()).digest() for i in range(3)})==3
for path in audio.glob('*.wav'):
    with wave.open(str(path)) as clip:
        assert clip.getframerate()==32000 and clip.getnframes()>500
print(len(story['gear']), 'items,',len(families),'model sets,',len(list(audio.glob('*.wav'))),'audio clips')
