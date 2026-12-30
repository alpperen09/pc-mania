import numpy as np,struct,zlib,os
os.chdir(os.path.dirname(__file__))
def chunk(t,data):
 return struct.pack('>I',len(data))+t+data+struct.pack('>I',zlib.crc32(t+data))
def png(data):
 h,w,_=data.shape
 return b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\x00'+row.tobytes() for row in data),8))+chunk(b'IEND',b'')
w,h=2400,600
y,x=np.mgrid[0:h,0:w].astype('float32')
x/=w;y/=h
def gauss(a):return np.exp(-a*a)
def rgb(a,c):return a[:,:,None]*np.array(c,dtype='float32')
bg=rgb(1-x*.3,(17,22,38))+rgb(gauss((x-.67)/.4)*gauss((y-.57)/.9),(8,23,59))
for i in range(4):
 f= .6+.24*np.cos(12*x+.2+i*1.0)+.19*np.sin(20*x+1.9+i*.8)+.05*i
 if i==0:f=.49+.40*np.sin(9.5*x-2.6)
 if i==3:f=.91-.53*np.sin(8.8*x-4.3)
 scale=.065+.22*(.5+.5*np.cos(13*x+i*1.55))
 u=(y-f)/scale
 if i%2:u=-u
 intensity=gauss(u*.76)*.28+gauss(u*2.8)*.45+gauss(u*18)*.45+gauss(u*67)*.65
 intensity+=gauss((u-.16)*1.9)*.09*(.5+.5*np.sin(124*u+15*x))
 intensity*=.18+.65*(.5+.5*np.cos(12*x-i*.8))
 intensity*=np.clip((x-.27)*3.2,0,1)
 v=.5+.5*np.sin(8.9*x+i*.6-2)
 c=rgb(v,(22,186,255))+rgb(1-v,(87,59,255))
 if i==1:c=rgb(v,(15,139,247))+rgb(1-v,(205,70,255))
 bg+=intensity[:,:,None]*c
bg*=1-np.clip((.55-x)*4,0,1)[:,:,None]*.18
bg+=np.random.default_rng(20).normal(0,1.05,x.shape)[:,:,None]
open('silk.png','wb').write(png(np.clip(bg,0,255).astype('uint8')))
open('sample.png','wb').write(png(np.clip(bg[::2,::2],0,255).astype('uint8')))
