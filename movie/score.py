"""Original stereo cue for the rift. Times in seconds, pitches in MIDI notes."""
import numpy as np,wave
rng=np.random.default_rng(932)
sr=48000
out=np.zeros((round(20.8*sr),2))
def add(start,data,pan=0):
 i=round(start*sr)
 n=min(len(data),len(out)-i)
 out[i:i+n]+=data[:n,None]*np.sqrt([1-pan,1+pan])
def time(length):return np.arange(round(length*sr))/sr
def key(start,m,v=.08,d=2,pan=0,bell=False):
 t=time(d); f=440*2**((m-69)/12)
 ph=2*np.pi*f*t+.042*np.sin(2*np.pi*4*t)
 if bell:
  note=(np.sin(ph)+.4*np.sin(2.008*ph)*np.exp(-4*t)+.16*np.sin(3.48*ph)*np.exp(-7*t))*(1-np.exp(-220*t))*np.exp(-4*t/d)
 else:note=(np.sin(ph)+.32*np.sin(ph*2.002)+.18*np.sin(ph*.997))*(1-np.exp(-6*t))*np.exp(-1.8*t/d)
 add(start,v*note*np.minimum(1,(d-t)*8),pan)
def air(center,d,v,pan=0):
 t=time(d); s=rng.normal(0,1,len(t)); w=np.hanning(129); s=np.convolve(s,w/np.linalg.norm(w),'same')
 add(center-d/2,v*s*np.sin(np.pi*t/d)**3,pan)
def chirp(start,d,f,g,v,pan=0):
 t=time(d); add(start,v*np.sin(2*np.pi*(f*t+.5*(g-f)*t*t/d))*np.sin(np.pi*t/d)**1.5,pan)
for at,ch,d in [(0,[38,45,53,57,64],4.6),(3.95,[34,41,53,60,65],3.4),(6.64,[43,50,58,62],2.67),(8.9,[46,53,62,65],2.38),(11.17,[41,48,57,64,67],4.6),(14.42,[36,43,52,55,62],5.9)]:
 for i,m in enumerate(ch):key(at+i*.047,m,.078 if i<2 else .041,d,(-1)**i*.38)
for i,m in enumerate([62,69,72,76,77,81,84,88]):
 key(1.6+2.44*(i/8)**.65,m,.065,1.55,(i-4)/7,True)
air(3.73,2.78,.11);chirp(2.32,1.9,90,384,.055);chirp(4,.89,136,27,.28)
air(5.7,1.67,.16,.6);air(6.85,1.25,.10,-.64);chirp(5,.97,330,72,.072,.44)
for at in (7.46,8.22,8.54):
 chirp(at,.155,825,720,.045,-.24)
chirp(8.85,.18,345,1049,.097);chirp(9.02,.18,879,1257,.054)
for i,m in enumerate([74,77,81,86]):key(9.02+.175*i,m,.089,1.8,(-1)**i*.28,True)
air(11.2,1.32,.07)
for i,m in enumerate([65,72,76,81,79,77,72,76]):
 key([11.23,11.55,11.85,12.42,13.03,13.32,14.42,15.19][i],m,.08,3.7,(-1)**i*.36,True)
for j in [14.65,16.15,17.65]:
 for dt in [0,.17]:chirp(j+dt,.108,109,50,.085)
for sec,g in [(.16,.18),(.29,.13),(.41,.086)]:
 k=int(sec*sr);out[k:]+=g*out[:-k,::-1]
out[-2*sr:]*=np.linspace(1,0,2*sr)[:,None]
with wave.open('../cue.wav','wb') as w:
 w.setparams((2,2,sr,0,'NONE','NONE'));w.writeframes((np.tanh(out*1.33)*28000).astype('<i2').tobytes())
