from pathlib import Path
import numpy as np,wave
root=Path(__file__).resolve().parents[1]/'Assets/Resources'
rate=44100
def save(name,s):
 with wave.open(str(root/(name+'.wav')),'wb') as w:
  w.setnchannels(1);w.setframerate(rate);w.setsampwidth(2)
  w.writeframes((s*(26500/max(abs(s)))).astype('<i2').tobytes())
def echo(s):
 r=s.copy()
 for sec,gain in [(.09,.25),(.18,.19),(.43,.12),(.71,.08),(.94,.04)]:
  delay=round(sec*rate);r[delay:]+=gain*s[:-delay]
 return r
t=np.arange(rate*6)/rate
env=np.minimum(1,t/.48)**2*np.exp(-np.maximum(0,t-3.1)*2.65)
phi=2*np.pi*(96.4*t+.085*np.sin(3.1*t)+.2*np.exp(-5*t))
horn=sum(np.sin(k*phi)*g for k,g in [(1,1),(2,.52),(3,.34),(4,.11),(6,.07)])+.45*np.sin(1.49*phi)
save('Breakwater',echo(env*horn))
s=np.zeros_like(t)
for hit,g in [(0,.97),(.31,.78),(1.01,1.12)]:
 x=np.maximum(0,t-hit)
 for hz,a in [(293,.6),(579,.33),(1109,.21),(2196,.12),(4317,.04)]:
  s+=g*a*np.sin(2*np.pi*hz*x)*np.exp(-x*(6.5+hz/395)*(1 if hit<1 else .49))*(1-np.exp(-950*x))
save('Knock',echo(s)[:rate*3])
