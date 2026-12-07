import struct,collections,sys,json
b=open(sys.argv[1],'rb').read()
n=struct.unpack_from('<i',b,0)[0]
offs=[struct.unpack_from('<i',b,4+4*i)[0] for i in range(n)]+[len(b)-(4+4*n)]
base=4+4*n
levels=[]
for i in range(n):
    r=b[base+offs[i]:base+offs[i+1]]
    h=r[0]; cnt=r[1]
    tiles=[struct.unpack_from('<H',r,2+2*k)[0] for k in range(cnt)]
    rest=r[2+2*cnt:]
    ftue=[]
    if rest:
        fc=rest[0]; ftue=[struct.unpack_from('<H',rest,1+2*k)[0] for k in range(fc)]
        extra=rest[1+2*fc:]
    else: extra=b''
    levels.append(dict(i=i,h=h,cnt=cnt,tiles=tiles,ftue=ftue,extra=extra.hex()))
json.dump(levels,open(sys.argv[2],'w'))
C=collections.Counter
print('hdr low3',C(l['h']&7 for l in levels))
print('icons',C(l['h']>>3 for l in levels))
print('total%3',C((l['cnt']+len(l['ftue']))%3 for l in levels))
print('extra nonempty',sum(1 for l in levels if l['extra']))
allt=[t for l in levels for t in l['tiles']+l['ftue']]
print('layer',sorted(C(t>>10 for t in allt).items()))
print('x(b6-9)',sorted(C((t>>6)&15 for t in allt).items()))
print('low6',sorted(C(t&63 for t in allt).items()))
print('low2',sorted(C(t&3 for t in allt).items()))
print('tilecounts',sorted(C(l['cnt']+len(l['ftue']) for l in levels).items()))
