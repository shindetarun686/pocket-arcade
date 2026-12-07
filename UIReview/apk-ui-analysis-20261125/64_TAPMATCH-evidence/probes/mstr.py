import re,sys
data=open(sys.argv[1],'rb').read()
strs=[s.decode('utf-8','replace') for s in data.split(b'\x00')]
strs=[s for s in strs if 2<len(s)<300]
pat=re.compile(sys.argv[2])
w=int(sys.argv[3]) if len(sys.argv)>3 else 0
shown=set()
for i,s in enumerate(strs):
    if pat.search(s):
        for j in range(max(0,i-w),min(len(strs),i+w+1)):
            if j not in shown: shown.add(j); print(j,strs[j])
