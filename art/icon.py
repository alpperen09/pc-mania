import struct,zlib,os
import numpy as np
os.chdir(os.path.dirname(__file__))
def chunk(k,d):return struct.pack('>I',len(d))+k+d+struct.pack('>I',zlib.crc32(k+d))
def generate(n):
 y,x=np.mgrid[0:n*4,0:n*4].astype('float32')
 y=(y+.5)*42/(n*4);x=(x+.5)*42/(n*4)
 a=np.hypot(np.maximum(abs(x-21)-9,0),np.maximum(abs(y-21)-9,0))
 t=(x+y)/84
 c=np.stack([65-29*t,164-85*t,255-12*t,np.where(a<=12,255,0)],axis=-1)
 X=x-21;Y=y-24
 r=np.hypot(X,Y)
 q=np.clip((X*8-Y*10)/164,0,1)
 mark=(((abs(r-13)<1.52)&(Y<2.5))|(np.hypot(X-8*q,Y+10*q)<1.6)|(r<3.5)| (np.hypot(abs(X)-12.8,Y-2.3)<1.5))
 c[mark]=255
 c=c.reshape(n,4,n,4,4).mean((1,3)).astype('uint8')
 return b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',n,n,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\0'+row.tobytes() for row in c)))+chunk(b'IEND',b'')
sizes=[16,24,32,48,64,128,256]
header=struct.pack('<HHH',0,1,len(sizes));data=b''
for n in sizes:
 buf=generate(n)
 header+=struct.pack('<BBBBHHII',n%256,n%256,0,0,1,32,len(buf),6+16*len(sizes)+len(data))
 data+=buf
open('mania.ico','wb').write(header+data)
