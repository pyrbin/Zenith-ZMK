# Usage: python read.py CURRENT.UF2   (lists the starts and crashes saved by crash.c)
import struct,sys
d=open(sys.argv[1],'rb').read(); m={}
for o in range(0,len(d)-511,512):
    h=struct.unpack('<8I',d[o:o+32])
    if h[0]==0x0A324655: m[h[3]]=d[o+32:o+32+h[4]]
p=b''.join(m.get(0xE8000+i*256,b'\xff'*256) for i in range(16)); n=0
for i in range(64):
    r=p[i*64:i*64+64]; v=struct.unpack('<9I',r[:36])
    if v[0]!=0xC4A54106: break
    n+=1; t=r[36:].split(b'\0')[0].decode('latin1')
    print('START' if v[1]==0xB007 else 'CRASH',f'reason={v[1]:#x} pc={v[2]:#x} lr={v[3]:#x} r0={v[5]:#x} cfsr={v[6]:#x} uptime={v[8]/1000:.0f}s thread={t}')
print('records:',n)
